using System.Text.Json.Serialization;
using ProstoERP.Contracts.Common.Mobile;

namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPagesResponse(
    [property: JsonPropertyName("Data")] IReadOnlyList<InformationPageResponse> Data,
    [property: JsonPropertyName("Session")] EmployeeSession Session)
{
    [JsonPropertyName("Success")]
    public bool Success => true;

    [JsonPropertyName("Count")]
    public int Count => Data.Count;
}
