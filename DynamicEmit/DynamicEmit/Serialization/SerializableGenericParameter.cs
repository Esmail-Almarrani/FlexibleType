using System.Reflection;

namespace DynamicEmit.Serialization;

public sealed class SerializableGenericParameter
{
    public string Name { get; set; } = string.Empty;
    public GenericParameterAttributes Attributes { get; set; } = GenericParameterAttributes.None;
    public string? BaseTypeConstraintAssemblyQualifiedName { get; set; }
    public List<string> InterfaceConstraintAssemblyQualifiedNames { get; set; } = [];
}
