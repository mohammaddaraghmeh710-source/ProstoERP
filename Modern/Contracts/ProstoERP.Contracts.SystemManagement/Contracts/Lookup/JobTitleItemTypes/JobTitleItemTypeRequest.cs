namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;

public sealed record JobTitleItemTypeRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<JobTitleItemTypeDetailRequest> Details { get; init; }
}
