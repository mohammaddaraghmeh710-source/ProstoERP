namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;

public sealed record SystemGuideLevelResponse
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required int SortOrder { get; init; }
    public IReadOnlyList<SystemGuideLevelDetailResponse> Details { get; init; } = [];
}
