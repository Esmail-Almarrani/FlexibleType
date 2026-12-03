using System.Reflection;

namespace DynamicEmit;

public sealed class TypeDescriptor
{
    public required string Name { get; init; }
    public string? Namespace { get; init; }
    public DynamicKind Kind { get; init; } = DynamicKind.Class;
    public TypeAttributes Attributes { get; init; } = TypeAttributes.Public;
    public Type BaseType { get; init; } = typeof(object);
    public Type EnumUnderlyingType { get; init; } = typeof(int);
    public List<Type> Interfaces { get; } = [];
    public List<PropertyDescriptor> Properties { get; } = [];
    public List<AttributeDescriptor> AttributesList { get; } = [];
    public List<MethodDescriptor> Methods { get; } = [];
    public List<EnumMemberDescriptor> EnumMembers { get; } = [];
    public List<GenericParameterDescriptor> GenericParameters { get; } = [];
    public bool IsFlagsEnum { get; init; }
}
