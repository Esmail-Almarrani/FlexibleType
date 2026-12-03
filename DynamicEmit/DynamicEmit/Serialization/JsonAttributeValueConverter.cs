using System;
using System.Globalization;
using System.Text.Json;

namespace DynamicEmit.Serialization;

public static class JsonAttributeValueConverter
{
    public static object? NormalizeValue(object? rawValue, Type? targetType = null)
    {
        if (rawValue is null)
            return null;

        if (rawValue is not JsonElement element)
        {
            return targetType is not null ? ConvertToTargetType(rawValue, targetType) : rawValue;
        }

        return ConvertJsonElement(element, targetType);
    }

    private static object? ConvertJsonElement(JsonElement element, Type? targetType)
    {
        var effectiveTarget = targetType is not null
            ? (Nullable.GetUnderlyingType(targetType) ?? targetType)
            : null;

        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;

            case JsonValueKind.String:
                {
                    var text = element.GetString();
                    if (text is null) return null;

                    if (effectiveTarget == typeof(Type))
                        return Type.GetType(text, throwOnError: true);

                    if (effectiveTarget is { IsEnum: true })
                        return Enum.Parse(effectiveTarget, text, ignoreCase: true);

                    if (effectiveTarget == typeof(Guid) && Guid.TryParse(text, out var guid))
                        return guid;

                    return text;
                }

            case JsonValueKind.True:
            case JsonValueKind.False:
                return element.GetBoolean();

            case JsonValueKind.Number:
                {
                    if (effectiveTarget is { IsEnum: true })
                    {
                        var underlying = Enum.GetUnderlyingType(effectiveTarget);
                        var numVal = ConvertJsonNumberToUnderlying(element, underlying);
                        return Enum.ToObject(effectiveTarget, numVal);
                    }

                    if (effectiveTarget == typeof(byte) && element.TryGetByte(out var b)) return b;
                    if (effectiveTarget == typeof(sbyte) && element.TryGetSByte(out var sb)) return sb;
                    if (effectiveTarget == typeof(short) && element.TryGetInt16(out var s)) return s;
                    if (effectiveTarget == typeof(ushort) && element.TryGetUInt16(out var us)) return us;
                    if (effectiveTarget == typeof(int) && element.TryGetInt32(out var i)) return i;
                    if (effectiveTarget == typeof(uint) && element.TryGetUInt32(out var ui)) return ui;
                    if (effectiveTarget == typeof(long) && element.TryGetInt64(out var l)) return l;
                    if (effectiveTarget == typeof(ulong) && element.TryGetUInt64(out var ul)) return ul;
                    if (effectiveTarget == typeof(float) && element.TryGetSingle(out var f)) return f;
                    if (effectiveTarget == typeof(double) && element.TryGetDouble(out var d)) return d;
                    if (effectiveTarget == typeof(decimal) && element.TryGetDecimal(out var dec)) return dec;

                    if (element.TryGetInt32(out var intVal)) return intVal;
                    if (element.TryGetInt64(out var longVal)) return longVal;
                    if (element.TryGetDouble(out var dblVal)) return dblVal;
                    return element.GetDecimal();
                }

            case JsonValueKind.Array:
                {
                    var length = element.GetArrayLength();
                    var elementType = effectiveTarget is { IsArray: true }
                        ? effectiveTarget.GetElementType()!
                        : typeof(object);

                    var array = Array.CreateInstance(elementType, length);
                    var idx = 0;
                    foreach (var item in element.EnumerateArray())
                    {
                        var convertedItem = ConvertJsonElement(item, elementType);
                        array.SetValue(convertedItem, idx++);
                    }
                    return array;
                }

            case JsonValueKind.Object:
                throw new InvalidCastException($"JSON object cannot be converted to '{effectiveTarget?.Name ?? "object"}'.");

            default:
                throw new NotSupportedException($"Unsupported JSON value kind '{element.ValueKind}' for attribute conversion.");
        }
    }

    private static object ConvertJsonNumberToUnderlying(JsonElement element, Type underlyingType)
    {
        if (underlyingType == typeof(byte) && element.TryGetByte(out var b)) return b;
        if (underlyingType == typeof(sbyte) && element.TryGetSByte(out var sb)) return sb;
        if (underlyingType == typeof(short) && element.TryGetInt16(out var s)) return s;
        if (underlyingType == typeof(ushort) && element.TryGetUInt16(out var us)) return us;
        if (underlyingType == typeof(int) && element.TryGetInt32(out var i)) return i;
        if (underlyingType == typeof(uint) && element.TryGetUInt32(out var ui)) return ui;
        if (underlyingType == typeof(long) && element.TryGetInt64(out var l)) return l;
        if (underlyingType == typeof(ulong) && element.TryGetUInt64(out var ul)) return ul;
        return element.GetInt32();
    }

    private static object? ConvertToTargetType(object value, Type targetType)
    {
        var effective = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (effective.IsInstanceOfType(value))
            return value;

        if (effective.IsEnum && value is string str)
            return Enum.Parse(effective, str, ignoreCase: true);

        if (effective == typeof(Type) && value is string typeName)
            return Type.GetType(typeName, throwOnError: true);

        return Convert.ChangeType(value, effective, CultureInfo.InvariantCulture);
    }
}