namespace DynamicEmit;

public sealed class PropertyDescriptor
{

    public required string Name { get; init; }
    public required Type PropertyType { get; init; }
    public bool CanRead { get; init; } = true;
    public bool CanWrite { get; init; } = true;
    public bool IsVirtual { get; init; }
}
