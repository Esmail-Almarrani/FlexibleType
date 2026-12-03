using System.Reflection;

namespace DynamicEmit;

internal sealed class PropertyInvoker<TTarget, TProp> : IPropertyInvoker
    where TTarget : class
{
    private readonly Func<TTarget, TProp>? _getter;
    private readonly Action<TTarget, TProp>? _setter;

    public Type PropertyType => typeof(TProp);
    public bool CanRead => _getter is not null;
    public bool CanWrite => _setter is not null;

    public PropertyInvoker(MethodInfo? getMethod, MethodInfo? setMethod)
    {
        if (getMethod is not null)
            _getter = getMethod.CreateDelegate<Func<TTarget, TProp>>();

        if (setMethod is not null)
            _setter = setMethod.CreateDelegate<Action<TTarget, TProp>>();
    }

    public object? GetObject(object instance)
    {
        if (_getter is null)
            throw new InvalidOperationException("Property is not readable.");

        return _getter((TTarget)instance);
    }

    public T GetTyped<T>(object instance)
    {
        if (_getter is null)
            throw new InvalidOperationException("Property is not readable.");

        var value = _getter((TTarget)instance);

        if (typeof(T) == typeof(TProp))
            return (T)(object)value!;

        if (value is null)
            return default!;

        if (value is T direct)
            return direct;

        return (T)Convert.ChangeType(value, typeof(T))!;
    }

    public void SetObject(object instance, object? value)
    {
        if (_setter is null)
            throw new InvalidOperationException("Property is not writable.");

        if (value is null)
        {
            if (typeof(TProp).IsValueType && Nullable.GetUnderlyingType(typeof(TProp)) is null)
                throw new NullReferenceException($"Cannot assign null to non-nullable value type '{typeof(TProp).Name}'.");

            _setter((TTarget)instance, default!);
            return;
        }

        if (value is TProp typed)
        {
            _setter((TTarget)instance, typed);
            return;
        }

        var converted = (TProp)Convert.ChangeType(value, typeof(TProp))!;
        _setter((TTarget)instance, converted);
    }
}
