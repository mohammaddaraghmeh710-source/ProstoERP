namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;

public sealed record NationalityResponse
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required int SortOrder { get; init; }
    public IReadOnlyList<NationalityDetailResponse> Details { get; init; } = [];
}
