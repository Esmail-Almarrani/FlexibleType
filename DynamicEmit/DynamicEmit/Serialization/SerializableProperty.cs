namespace DynamicEmit.Serialization;

public sealed class SerializableProperty
{
    public string Name { get; set; } = string.Empty;
    public string PropertyTypeAssemblyQualifiedName { get; set; } = typeof(object).AssemblyQualifiedName!;
    public bool CanRead { get; set; } = true;
    public bool CanWrite { get; set; } = true;
    public bool IsVirtual { get; set; }
}
