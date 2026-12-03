using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit.Fluent;

public sealed partial class DynamicTypeBuilder
{
    private string _name;
    private string? _namespace;
    private DynamicKind _kind = DynamicKind.Class;
    private TypeAttributes _attributes = TypeAttributes.Public;
    private Type _baseType = typeof(object);
    private Type _enumUnderlyingType = typeof(int);
    private bool _isFlags;
    private readonly List<Type> _interfaces = [];
    private readonly List<PropertyDescriptor> _properties = [];
    private readonly List<EnumMemberDescriptor> _enumMembers = [];

    private DynamicTypeBuilder(string name) => _name = name;

    public static DynamicTypeBuilder Create(string name) => new(name);

    public DynamicTypeBuilder InNamespace(string ns)
    {
        _namespace = ns;
        return this;
    }

    public DynamicTypeBuilder AsClass(Type? baseType = null)
    {
        _kind = DynamicKind.Class;
        _baseType = baseType ?? typeof(object);
        _attributes = TypeAttributes.Public | TypeAttributes.Class;
        return this;
    }

    public DynamicTypeBuilder AsStruct()
    {
        _kind = DynamicKind.Struct;
        _baseType = typeof(ValueType);
        _attributes = TypeAttributes.Public | TypeAttributes.SequentialLayout | TypeAttributes.Sealed;
        return this;
    }

    public DynamicTypeBuilder AsEnum(Type? underlyingType = null, bool flags = false)
    {
        _kind = DynamicKind.Enum;
        _enumUnderlyingType = underlyingType ?? typeof(int);
        _isFlags = flags;
        _attributes = TypeAttributes.Public;
        return this;
    }

    public DynamicTypeBuilder WithEnumMember(string name, object value)
    {
        _enumMembers.Add(new EnumMemberDescriptor { Name = name, Value = value });
        return this;
    }

    public DynamicTypeBuilder Implements<TInterface>() where TInterface : class
    {
        _interfaces.Add(typeof(TInterface));
        return this;
    }

    public DynamicTypeBuilder WithProperty<TProp>(string name, bool canRead = true, bool canWrite = true, bool isVirtual = false)
    {
        _properties.Add(new PropertyDescriptor
        {
            Name = name,
            PropertyType = typeof(TProp),
            CanRead = canRead,
            CanWrite = canWrite,
            IsVirtual = isVirtual
        });
        return this;
    }




    public TypeDescriptor BuildDescriptor()
    {
        var fullName = string.IsNullOrWhiteSpace(_namespace) ? _name : $"{_namespace}.{_name}";
        var desc = new TypeDescriptor
        {
            Name = fullName,
            Namespace = _namespace,
            Kind = _kind,
            Attributes = _attributes,
            BaseType = _baseType,
            EnumUnderlyingType = _enumUnderlyingType,
            IsFlagsEnum = _isFlags
        };
        desc.Interfaces.AddRange(_interfaces);
        desc.Properties.AddRange(_properties);
        desc.AttributesList.AddRange(_attributesList);
        desc.Methods.AddRange(_methods);
        desc.GenericParameters.AddRange(_typeGenericParams);

        desc.EnumMembers.AddRange(_enumMembers);
        return desc;
    }

    public DynamicTypeBuilder InheritsFrom<T>()
    {
        _baseType= typeof(T);
        return this;
    }
}

public partial class DynamicTypeBuilder
{
    private readonly List<AttributeDescriptor> _attributesList = [];
    private readonly List<MethodDescriptor> _methods = [];
    private readonly List<string> _genericParameters = [];

    public DynamicTypeBuilder WithGenericParameters(params string[] names)
    {
        _genericParameters.AddRange(names);
        return this;
    }

    public DynamicTypeBuilder WithAttribute<TAttr>(params object?[] ctorArgs) where TAttr : Attribute
    {
        _attributesList.Add(new AttributeDescriptor
        {
            AttributeType = typeof(TAttr),
            ConstructorArguments = ctorArgs
        });
        return this;
    }

    public DynamicTypeBuilder WithMethod(
        string name,
        Type returnType,
        Action<ILGenerator> emitBody,
        Type[]? parameterTypes = null,
        MethodAttributes attributes = MethodAttributes.Public | MethodAttributes.HideBySig)
    {
        _methods.Add(new MethodDescriptor
        {
            Name = name,
            ReturnType = returnType,
            ParameterTypes = parameterTypes ?? Type.EmptyTypes,
            Attributes = attributes,
            EmitBody = emitBody
        });
        return this;
    }
}
public partial class DynamicTypeBuilder
{
    private readonly List<GenericParameterDescriptor> _typeGenericParams = [];

    public DynamicTypeBuilder WithGenericParameter(
        string name,
        GenericParameterAttributes attributes = GenericParameterAttributes.None,
        Type? baseConstraint = null,
        params Type[] interfaceConstraints)
    {
        var gp = new GenericParameterDescriptor
        {
            Name = name,
            Attributes = attributes,
            BaseTypeConstraint = baseConstraint
        };
        gp.InterfaceConstraints.AddRange(interfaceConstraints);
        _typeGenericParams.Add(gp);
        return this;
    }
}