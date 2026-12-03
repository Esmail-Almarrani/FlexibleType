namespace DynamicEmit.Serialization;

public sealed class AttributeDescriptorModel
{
    public string AttributeTypeAssemblyQualifiedName { get; set; } = string.Empty;
    public List<object?> ConstructorArguments { get; set; } = [];
    public Dictionary<string, object?> NamedProperties { get; set; } = [];
    public Dictionary<string, object?> NamedFields { get; set; } = [];
}
