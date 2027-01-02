using System.Text.Json.Serialization;

namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPageResponse
{
    [JsonPropertyName("ID")]
    public required int Id { get; init; }

    [JsonPropertyName("Title_Ar")]
    public required string TitleAr { get; init; }

    [JsonPropertyName("Title_En")]
    public required string TitleEn { get; init; }

    [JsonPropertyName("Summary_Ar")]
    public required string SummaryAr { get; init; }

    [JsonPropertyName("Summary_En")]
    public required string SummaryEn { get; init; }

    [JsonPropertyName("Details_Ar")]
    public required string DetailsAr { get; init; }

    [JsonPropertyName("Details_En")]
    public required string DetailsEn { get; init; }

    [JsonPropertyName("Item_Order")]
    public required int ItemOrder { get; init; }

    [JsonPropertyName("IsPublished")]
    public required bool IsPublished { get; init; }

    [JsonPropertyName("PublishMode")]
    public required string PublishMode { get; init; }

    [JsonPropertyName("StartUtc")]
    public required DateTime? StartUtc { get; init; }

    [JsonPropertyName("EndUtc")]
    public required DateTime? EndUtc { get; init; }

    [JsonPropertyName("VersionNumber")]
    public required int VersionNumber { get; init; }

    [JsonPropertyName("CreatedUtc")]
    public required DateTime CreatedUtc { get; init; }

    [JsonPropertyName("ModifiedUtc")]
    public required DateTime? ModifiedUtc { get; init; }

    [JsonPropertyName("AllUserTypes")]
    public required bool AllUserTypes { get; init; }

    [JsonPropertyName("AccessRevision")]
    public required int AccessRevision { get; init; }

    [JsonPropertyName("UserTypeIDs")]
    public required IReadOnlyList<int> UserTypeIds { get; init; }
}
