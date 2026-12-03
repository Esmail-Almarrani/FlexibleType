using DynamicEmit.Serialization;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit.Core;

public abstract partial class DynamicEmitterBase : IDisposable
{
    private bool _disposed;

    protected bool IsDisposed => _disposed;

    protected void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public Type EmitOrGet(TypeDescriptor descriptor, string cacheKey)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        return EmitOrGetCore(descriptor, cacheKey);
    }

    protected abstract Type EmitOrGetCore(TypeDescriptor descriptor, string cacheKey);

    protected Type EmitTypeDefinition(ModuleBuilder moduleBuilder, TypeDescriptor desc)
    {
        ArgumentNullException.ThrowIfNull(moduleBuilder);
        ArgumentNullException.ThrowIfNull(desc);

        if (desc.Kind == DynamicKind.Enum)
            return EmitEnumDefinition(moduleBuilder, desc);

        var isStruct = desc.Kind == DynamicKind.Struct;
        var baseType = isStruct ? typeof(ValueType) : desc.BaseType;
        var attrs = isStruct
            ? (desc.Attributes | TypeAttributes.SequentialLayout | TypeAttributes.Sealed)
            : desc.Attributes;

        var typeBuilder = moduleBuilder.DefineType(desc.Name, attrs, baseType);

        // 1. معاملات النوع العامة وقيودها
        desc.ApplyGenericParameters(typeBuilder);

        // 2. الواجهات
        foreach (var iface in desc.Interfaces)
            typeBuilder.AddInterfaceImplementation(iface);

        // 3. منشئ افتراضي للكلاسات
        if (!isStruct)
        {
            var baseCtor = baseType.GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);

            if (baseCtor is not null)
            {
                var ctor = typeBuilder.DefineConstructor(
                    MethodAttributes.Public,
                    CallingConventions.Standard,
                    Type.EmptyTypes);
                var il = ctor.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call, baseCtor);
                il.Emit(OpCodes.Ret);
            }
        }

        // 4. السمات على النوع
        foreach (var attrDesc in desc.AttributesList)
            ApplyAttribute(typeBuilder.SetCustomAttribute, attrDesc);


        var useDictionaryBacking = typeof(DynamicEntityObject).IsAssignableFrom(baseType);

        foreach (var prop in desc.Properties)
        {
            if (useDictionaryBacking)
                // 5. الخصائص التلقائية
                EmitDictionaryProperty(typeBuilder, prop);
            else
                // 5. الخصائص
                EmitAutoProperty(typeBuilder, prop);
        }

        // 6. الدوال المخصصة
        foreach (var methodDesc in desc.Methods)
        {
            var methodBuilder = typeBuilder.DefineMethod(
                methodDesc.Name,
                methodDesc.Attributes,
                methodDesc.ReturnType,
                methodDesc.ParameterTypes);

            methodDesc.ApplyGenericParameters(methodBuilder);

            foreach (var attrDesc in methodDesc.AttributesList)
                ApplyAttribute(methodBuilder.SetCustomAttribute, attrDesc);

            var il = methodBuilder.GetILGenerator();
            if (methodDesc.EmitBody is not null)
                methodDesc.EmitBody(il);
            else
                EmitDefaultReturn(il, methodDesc.ReturnType);
        }

        return typeBuilder.CreateType();
        //return created.FullName ?? desc.Name;
    }

    protected Type EmitEnumDefinition(ModuleBuilder moduleBuilder, TypeDescriptor desc)
    {
        ArgumentNullException.ThrowIfNull(moduleBuilder);
        ArgumentNullException.ThrowIfNull(desc);

        var enumBuilder = moduleBuilder.DefineEnum(desc.Name, desc.Attributes, desc.EnumUnderlyingType);

        if (desc.IsFlagsEnum)
            ApplyAttribute(enumBuilder.SetCustomAttribute, new AttributeDescriptor { AttributeType = typeof(FlagsAttribute) });

        foreach (var attrDesc in desc.AttributesList)
            ApplyAttribute(enumBuilder.SetCustomAttribute, attrDesc);

        foreach (var member in desc.EnumMembers)
        {
            var converted = Convert.ChangeType(member.Value, desc.EnumUnderlyingType);
            enumBuilder.DefineLiteral(member.Name, converted);
        }

        return enumBuilder.CreateType();
        //return created.FullName ?? desc.Name;
    }

    protected static void EmitAutoProperty(TypeBuilder typeBuilder, PropertyDescriptor prop)
    {
        var fieldBuilder = typeBuilder.DefineField(
            $"<{prop.Name}>k__BackingField",
            prop.PropertyType,
            FieldAttributes.Private);

        var propBuilder = typeBuilder.DefineProperty(
            prop.Name,
            PropertyAttributes.None,
            prop.PropertyType,
            null);

        var methodAttrs = MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig;
        if (prop.IsVirtual)
            methodAttrs |= MethodAttributes.Virtual | MethodAttributes.NewSlot;

        if (prop.CanRead)
        {
            var getter = typeBuilder.DefineMethod($"get_{prop.Name}", methodAttrs, prop.PropertyType, Type.EmptyTypes);
            var il = getter.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, fieldBuilder);
            il.Emit(OpCodes.Ret);
            propBuilder.SetGetMethod(getter);
        }

        if (prop.CanWrite)
        {
            var setter = typeBuilder.DefineMethod($"set_{prop.Name}", methodAttrs, null, [prop.PropertyType]);
            var il = setter.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Stfld, fieldBuilder);
            il.Emit(OpCodes.Ret);
            propBuilder.SetSetMethod(setter);
        }
    }

    protected static void ApplyAttribute(Action<CustomAttributeBuilder> setter, AttributeDescriptor attrDesc)
    {
        var (ctor, normalizedCtorArgs) = ResolveConstructorAndArguments(
            attrDesc.AttributeType,
            attrDesc.ConstructorArguments);

        var namedProps = new List<PropertyInfo>();
        var propValues = new List<object?>();
        foreach (var (key, rawVal) in attrDesc.NamedProperties)
        {
            if (attrDesc.AttributeType.GetProperty(key) is { CanWrite: true } prop)
            {
                namedProps.Add(prop);
                propValues.Add(JsonAttributeValueConverter.NormalizeValue(rawVal, prop.PropertyType));
            }
        }

        var namedFields = new List<FieldInfo>();
        var fieldValues = new List<object?>();
        foreach (var (key, rawVal) in attrDesc.NamedFields)
        {
            if (attrDesc.AttributeType.GetField(key) is { IsInitOnly: false } field)
            {
                namedFields.Add(field);
                fieldValues.Add(JsonAttributeValueConverter.NormalizeValue(rawVal, field.FieldType));
            }
        }

        var builder = new CustomAttributeBuilder(
            ctor,
            normalizedCtorArgs,
            namedProps.ToArray(),
            propValues.ToArray(),
            namedFields.ToArray(),
            fieldValues.ToArray());

        setter(builder);
    }

    protected static (ConstructorInfo Ctor, object?[] NormalizedArgs) ResolveConstructorAndArguments(
        Type attrType,
        object?[] rawArgs)
    {
        var ctors = attrType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        foreach (var ctor in ctors)
        {
            var parms = ctor.GetParameters();
            if (parms.Length != rawArgs.Length)
                continue;

            var normalized = new object?[rawArgs.Length];
            var matched = true;

            for (var i = 0; i < parms.Length; i++)
            {
                var targetType = parms[i].ParameterType;
                var raw = rawArgs[i];

                if (raw is null)
                {
                    if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null)
                    {
                        matched = false;
                        break;
                    }
                    normalized[i] = null;
                    continue;
                }

                try
                {
                    var converted = JsonAttributeValueConverter.NormalizeValue(raw, targetType);
                    if (converted is null)
                    {
                        if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null)
                        {
                            matched = false;
                            break;
                        }
                        normalized[i] = null;
                    }
                    else if (targetType.IsInstanceOfType(converted) ||
                             (Nullable.GetUnderlyingType(targetType) is { } u && u.IsInstanceOfType(converted)))
                    {
                        normalized[i] = converted;
                    }
                    else
                    {
                        matched = false;
                        break;
                    }
                }
                catch
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
                return (ctor, normalized);
        }

        throw new MissingMethodException(attrType.FullName, ".ctor");
    }

    protected static void EmitDefaultReturn(ILGenerator il, Type returnType)
    {
        if (returnType == typeof(void))
        {
            il.Emit(OpCodes.Ret);
            return;
        }

        var local = il.DeclareLocal(returnType);
        il.Emit(OpCodes.Ldloca_S, local);
        il.Emit(OpCodes.Initobj, returnType);
        il.Emit(OpCodes.Ldloc, local);
        il.Emit(OpCodes.Ret);
    }

    protected abstract void DisposeCore();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DisposeCore();
        GC.SuppressFinalize(this);
    }
}
public partial class DynamicEmitterBase
{

    protected static void EmitDictionaryProperty(TypeBuilder typeBuilder, PropertyDescriptor prop)
    {
        ArgumentNullException.ThrowIfNull(typeBuilder);
        ArgumentNullException.ThrowIfNull(prop);

        if (!typeof(DynamicEntityObject).IsAssignableFrom(typeBuilder.BaseType))
            throw new InvalidOperationException(
                $"Type '{typeBuilder.Name}' must inherit from '{nameof(DynamicEntityObject)}' to use dictionary-backed properties.");

        if (DynamicEntityObject.GetBagValueGenericMethod is null || DynamicEntityObject.SetBagValueGenericMethod is null)
            throw new MissingMethodException(nameof(DynamicEntityObject), "GetBagValue/SetBagValue");

        var propBuilder = typeBuilder.DefineProperty(
            prop.Name,
            PropertyAttributes.None,
            prop.PropertyType,
            null);

        var methodAttrs = MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig;
        if (prop.IsVirtual)
            methodAttrs |= MethodAttributes.Virtual | MethodAttributes.NewSlot;

        if (prop.CanRead)
        {
            var closedGetterHelper = DynamicEntityObject.GetBagValueGenericMethod.MakeGenericMethod(prop.PropertyType);
            var getter = typeBuilder.DefineMethod(
                $"get_{prop.Name}",
                methodAttrs,
                prop.PropertyType,
                Type.EmptyTypes);

            var il = getter.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldstr, prop.Name);
            il.Emit(OpCodes.Callvirt, closedGetterHelper);
            il.Emit(OpCodes.Ret);

            propBuilder.SetGetMethod(getter);
        }

        if (prop.CanWrite)
        {
            var closedSetterHelper = DynamicEntityObject.SetBagValueGenericMethod.MakeGenericMethod(prop.PropertyType);
            var setter = typeBuilder.DefineMethod(
                $"set_{prop.Name}",
                methodAttrs,
                null,
                [prop.PropertyType]);

            var il = setter.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldstr, prop.Name);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, closedSetterHelper);
            il.Emit(OpCodes.Ret);

            propBuilder.SetSetMethod(setter);
        }
    }
}