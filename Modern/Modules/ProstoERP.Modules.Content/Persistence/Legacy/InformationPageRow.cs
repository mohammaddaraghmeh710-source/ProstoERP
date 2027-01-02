namespace ProstoERP.Modules.Content.Persistence.Legacy;

internal sealed class InformationPageRow
{
    public required int Id { get; init; }
    public required string TitleAr { get; init; }
    public required string TitleEn { get; init; }
    public required string SummaryAr { get; init; }
    public required string SummaryEn { get; init; }
    public required string DetailsAr { get; init; }
    public required string DetailsEn { get; init; }
    public required int ItemOrder { get; init; }
    public required bool IsPublished { get; init; }
    public required string PublishMode { get; init; }
    public required DateTime? StartUtc { get; init; }
    public required DateTime? EndUtc { get; init; }
    public required int VersionNumber { get; init; }
    public required DateTime CreatedUtc { get; init; }
    public required DateTime? ModifiedUtc { get; init; }
    public required bool AllUserTypes { get; init; }
    public required int AccessRevision { get; init; }
    public required IReadOnlyList<int> UserTypeIds { get; init; }
}
