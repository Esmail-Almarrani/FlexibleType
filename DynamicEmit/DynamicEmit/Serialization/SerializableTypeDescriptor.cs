using System;
using System.Collections.Generic;
using System.Reflection;

namespace DynamicEmit.Serialization;

public sealed class SerializableTypeDescriptor
{
    public string Name { get; set; } = string.Empty;
    public string? Namespace { get; set; }
    public SerializableDynamicKind Kind { get; set; } = SerializableDynamicKind.Class;
    public TypeAttributes Attributes { get; set; } = TypeAttributes.Public;
    public string BaseTypeAssemblyQualifiedName { get; set; } = typeof(object).AssemblyQualifiedName!;
    public string EnumUnderlyingTypeAssemblyQualifiedName { get; set; } = typeof(int).AssemblyQualifiedName!;
    public bool IsFlagsEnum { get; set; }

    public List<string> InterfaceAssemblyQualifiedNames { get; set; } = [];
    public List<SerializableGenericParameter> GenericParameters { get; set; } = [];
    public List<SerializableProperty> Properties { get; set; } = [];
    public List<SerializableMethod> Methods { get; set; } = [];
    public List<SerializableEnumMember> EnumMembers { get; set; } = [];
    public List<AttributeDescriptorModel> AttributesList { get; set; } = [];
}