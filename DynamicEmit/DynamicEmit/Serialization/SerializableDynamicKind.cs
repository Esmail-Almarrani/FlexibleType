using System.Text.Json.Serialization;

namespace DynamicEmit.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SerializableDynamicKind
{
    Class,
    Struct,
    Enum
}
