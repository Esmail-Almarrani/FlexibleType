namespace DynamicEmit;

public readonly record struct PropertyEntry(string Name, IPropertyInvoker? Invoker);