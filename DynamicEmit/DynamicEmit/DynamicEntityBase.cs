using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Reflection.Emit;
using System.Text;

namespace DynamicEmit;

[RequiresUnreferencedCode("DynamicEntityBase inspects runtime properties via reflection when building accessors.")]
public abstract class DynamicEntityBase : DynamicObject
{
    private static readonly ConcurrentDictionary<Type, TypeAccessorMap> _typeMaps = new();

    private Type? _cachedType;
    private TypeAccessorMap? _cachedMap;

    public Type CachedType => _cachedType ??= GetType();
    
    public string TypeName => CachedType.FullName ?? CachedType.Name;
    
    protected TypeAccessorMap AccessorMap =>
        _cachedMap ??= _typeMaps.GetOrAdd(CachedType, static t => TypeAccessorMap.Build(t));

    public object? GetPropertyValue(string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        return AccessorMap.GetValue(this, propertyName);
    }

    public bool TryGetPropertyValue(string propertyName, out object? value)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            value = null;
            return false;
        }

        return AccessorMap.TryGetValue(this, propertyName, out value);
    }

    public T? GetPropertyValueFast<T>(string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        return AccessorMap.GetValueFast<T>(this, propertyName);
    }

    public void SetPropertyValue(string propertyName, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        AccessorMap.SetValue(this, propertyName, value);
    }

    public bool TrySetPropertyValue(string propertyName, object? value)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
            return false;

        return AccessorMap.TrySetValue(this, propertyName, value);
    }

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        return AccessorMap.TryGetValue(this, binder.Name, out result);
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        return AccessorMap.TrySetValue(this, binder.Name, value);
    }

    public override string ToString()
    {
        var entries = AccessorMap.Entries;
        if (entries.Length == 0)
            return CachedType.Name;

        var sb = new StringBuilder();
        sb.Append("{ ");
        for (var i = 0; i < entries.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            var entry = entries[i];
            var val = entry.Invoker is not null ? entry.Invoker.GetObject(this) : "<write-only>";
            sb.Append(entry.Name).Append(" = ").Append(val ?? "null");
        }
        sb.Append(" }");
        return sb.ToString();
    }

}


