namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;

public sealed record GenderRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<GenderDetailRequest> Details { get; init; }
}
