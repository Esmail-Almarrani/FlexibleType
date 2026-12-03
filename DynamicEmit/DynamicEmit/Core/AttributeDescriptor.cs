namespace DynamicEmit;

public sealed class AttributeDescriptor
{
    public required Type AttributeType { get; init; }
    public object?[] ConstructorArguments { get; init; } = [];
    public Dictionary<string, object?> NamedProperties { get; init; } = [];
    public Dictionary<string, object?> NamedFields { get; init; } = [];
}
