using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProstoERP.Framework.Common.Json;

public sealed class StringOrNumberToStringJsonConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Null => null,
            JsonTokenType.Number => reader.TryGetInt64(out var l)
                ? l.ToString(CultureInfo.InvariantCulture)
                : reader.TryGetDecimal(out var d)
                    ? d.ToString(CultureInfo.InvariantCulture)
                    : reader.GetDouble().ToString("G17", CultureInfo.InvariantCulture),
            _ => throw new JsonException($"Unexpected token type {reader.TokenType} for string property."),
        };
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else writer.WriteStringValue(value);
    }
}
