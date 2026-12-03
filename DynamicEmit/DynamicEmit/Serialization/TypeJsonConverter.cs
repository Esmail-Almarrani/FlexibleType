using System.Text.Json;
using System.Text.Json.Serialization;

namespace DynamicEmit.Serialization;

public sealed class TypeJsonConverter : JsonConverter<Type>
{
    public override Type? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        var typeName = reader.GetString();
        if (string.IsNullOrWhiteSpace(typeName))
            return null;

        return Type.GetType(typeName, throwOnError: true);
    }

    public override void Write(Utf8JsonWriter writer, Type value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        var name = value.AssemblyQualifiedName ?? value.FullName ?? value.Name;
        writer.WriteStringValue(name);
    }
}
