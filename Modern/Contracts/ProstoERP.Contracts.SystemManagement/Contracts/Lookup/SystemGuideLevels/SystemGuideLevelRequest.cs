namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;

public sealed record SystemGuideLevelRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<SystemGuideLevelDetailRequest> Details { get; init; }
}
