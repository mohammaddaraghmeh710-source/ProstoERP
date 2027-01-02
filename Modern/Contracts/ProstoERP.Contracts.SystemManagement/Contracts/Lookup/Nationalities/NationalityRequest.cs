namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;

public sealed record NationalityRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<NationalityDetailRequest> Details { get; init; }
}
