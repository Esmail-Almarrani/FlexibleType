using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace DynamicEmit;

public sealed class TypeAccessorMap
{
    private readonly Dictionary<string, IPropertyInvoker> _byName;

    public PropertyEntry[] Entries { get; }

    private TypeAccessorMap(PropertyEntry[] entries, Dictionary<string, IPropertyInvoker> byName)
    {
        Entries = entries;
        _byName = byName;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2055", Justification = "Generic invoker is instantiated over runtime type and property type.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "MakeGenericType is used for runtime-emitted types.")]
    public static TypeAccessorMap Build(Type type)
    {
        var props = type.GetProperties(BindingFlags.Instance | BindingFlags.Public);//.Where(p => p.GetCustomAttribute<NotMappedAttribute>() is not null ? true : false).ToArray();
        var entries = new PropertyEntry[props.Length];
        var map = new Dictionary<string, IPropertyInvoker>(props.Length, StringComparer.OrdinalIgnoreCase);
        var invokerGenericDef = typeof(PropertyInvoker<,>);

        for (var i = 0; i < props.Length; i++)
        {
            var prop = props[i];
            var getMethod = prop.CanRead ? prop.GetMethod : null;
            var setMethod = prop.CanWrite ? prop.GetMethod?.DeclaringType is not null ? prop.SetMethod : null : null;

            if (getMethod is null && setMethod is null)
            {
                entries[i] = new PropertyEntry(prop.Name, null);
                continue;
            }

            var closedType = invokerGenericDef.MakeGenericType(type, prop.PropertyType);
            var invoker = (IPropertyInvoker)Activator.CreateInstance(closedType, getMethod, setMethod)!;

            entries[i] = new PropertyEntry(prop.Name, invoker);
            map.TryAdd(prop.Name, invoker);
        }

        return new TypeAccessorMap(entries, map);
    }

    public bool TryGetValue(object instance, string propertyName, out object? value)
    {
        if (_byName.TryGetValue(propertyName, out var invoker) && invoker.CanRead)
        {
            value = invoker.GetObject(instance);
            return true;
        }

        value = null;
        return false;
    }

    public object? GetValue(object instance, string propertyName)
    {
        if (!_byName.TryGetValue(propertyName, out var invoker))
            throw new MissingMemberException(instance.GetType().FullName, propertyName);

        return invoker.GetObject(instance);
    }

    public T? GetValueFast<T>(object instance, string propertyName)
    {
        if (!_byName.TryGetValue(propertyName, out var invoker))
            throw new MissingMemberException(instance.GetType().FullName, propertyName);

        return invoker.GetTyped<T>(instance);
    }

    public bool TrySetValue(object instance, string propertyName, object? value)
    {
        if (_byName.TryGetValue(propertyName, out var invoker) && invoker.CanWrite)
        {
            invoker.SetObject(instance, value);
            return true;
        }

        return false;
    }

    public void SetValue(object instance, string propertyName, object? value)
    {
        if (!_byName.TryGetValue(propertyName, out var invoker))
            throw new MissingMemberException(instance.GetType().FullName, propertyName);

        invoker.SetObject(instance, value);
    }

}
