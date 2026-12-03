using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using DynamicEmit.Serialization;

namespace DynamicEmit.Core;

public static partial class AttributeEmitterExtensions
{
    public static void ApplyAttribute(this Action<CustomAttributeBuilder> setter, AttributeDescriptor attrDesc)
    {
        ArgumentNullException.ThrowIfNull(setter);
        ArgumentNullException.ThrowIfNull(attrDesc);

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

    private static (ConstructorInfo Ctor, object?[] NormalizedArgs) ResolveConstructorAndArguments(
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
}