using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace DynamicEmit;

public abstract class DynamicEntityObject : DynamicEntityBase
{
    internal static readonly MethodInfo? GetBagValueGenericMethod =
        typeof(DynamicEntityObject).GetMethod(
            nameof(DynamicEntityObject.GetDynamicPropertyValue),
            BindingFlags.Instance | BindingFlags.NonPublic);

    internal static readonly MethodInfo? SetBagValueGenericMethod =
        typeof(DynamicEntityObject).GetMethod(
            nameof(DynamicEntityObject.SetDynamicPropertyValue),
            BindingFlags.Instance | BindingFlags.NonPublic);
    
    public Dictionary<string, object?> PropertiesBag { get; } = new(StringComparer.OrdinalIgnoreCase);

    protected virtual T SetDynamicPropertyValue<T>(string propertyName)
    {
        if (!PropertiesBag.TryGetValue(propertyName, out var rawValue) || rawValue is null)
            return default!;

        if (rawValue is T direct)
            return direct;

        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (targetType.IsEnum)
        {
            return rawValue is string s
                ? (T)Enum.Parse(targetType, s, ignoreCase: true)
                : (T)Enum.ToObject(targetType, rawValue);
        }

        return (T)Convert.ChangeType(rawValue, targetType)!;
    }

    protected virtual void GetDynamicPropertyValue<T>(string propertyName, T value)
    {
        PropertiesBag[propertyName] = value;
    }
}


