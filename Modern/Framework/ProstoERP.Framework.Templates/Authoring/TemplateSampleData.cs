using System.Text.Json;
using ProstoERP.Framework.Templates.Core.Resources;

namespace ProstoERP.Framework.Templates.Authoring;

public static class TemplateSampleData
{
    public static Dictionary<string, object?> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(json.TrimStart('\uFEFF'));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new TemplateAuthoringException(TemplatesResource.AuthoringJsonObjectRequired);
            return (Dictionary<string, object?>)ConvertValue(document.RootElement)!;
        }
        catch (JsonException)
        {
            throw new TemplateAuthoringException(TemplatesResource.AuthoringJsonInvalid);
        }
    }

    private static object? ConvertValue(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                var result = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var property in value.EnumerateObject())
                {
                    if (result.ContainsKey(property.Name))
                        throw new TemplateAuthoringException(string.Format(TemplatesResource.AuthoringJsonDuplicate, property.Name));
                    result.Add(property.Name, ConvertValue(property.Value));
                }
                return result;
            case JsonValueKind.Array: return value.EnumerateArray().Select(ConvertValue).ToList();
            case JsonValueKind.String: return value.GetString();
            case JsonValueKind.Number: return value.TryGetDecimal(out var number) ? number : value.GetDouble();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            default: return null;
        }
    }
}
