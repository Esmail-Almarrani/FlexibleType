namespace DynamicEmit;

public interface IPropertyInvoker
{
    Type PropertyType { get; }
    bool CanRead { get; }
    bool CanWrite { get; }
    object? GetObject(object instance);
    T GetTyped<T>(object instance);
    void SetObject(object instance, object? value);
}
