namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPageContentResponse
{
    public required int Id { get; init; }
    public required Guid ObjectKey { get; init; }
    public required int ItemOrder { get; init; }
    public required bool IsPublished { get; init; }
    public required string PublishMode { get; init; }
    public required DateTime? StartUtc { get; init; }
    public required DateTime? EndUtc { get; init; }
    public required int VersionNumber { get; init; }
    public required int AccessRevision { get; init; }
    public required string Audience { get; init; }
    public required bool AllUserTypes { get; init; }
    public required bool AllCustomers { get; init; }
    public required IReadOnlyList<InformationPageDetailResponse> InformationPageDetails { get; init; }
    public required IReadOnlyList<InformationPageBrandResponse> InformationPageBrands { get; init; }
    public required IReadOnlyList<InformationPageRoleResponse> InformationPageRoles { get; init; }
}
