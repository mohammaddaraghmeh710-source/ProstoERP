using System.Text.Json.Serialization;

namespace ProstoERP.Contracts.Common.Mobile;

public sealed record EmployeeSession(
    [property: JsonPropertyName("UserID")] int UserID,
    [property: JsonPropertyName("ExpiresAt")] DateTime ExpiresAt,
    [property: JsonPropertyName("AbsoluteExpiresAt")] DateTime AbsoluteExpiresAt);
