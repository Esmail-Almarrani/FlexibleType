namespace DynamicEmit;

public sealed class EnumMemberDescriptor
{
    public required string Name { get; init; }
    public required object Value { get; init; } // يجب أن يطابق النوع الأساسي للـ Enum
}
