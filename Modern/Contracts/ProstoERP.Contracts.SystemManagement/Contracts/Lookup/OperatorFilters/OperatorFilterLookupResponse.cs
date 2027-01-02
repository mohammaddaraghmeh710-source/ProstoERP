using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;

public sealed record OperatorFilterLookupResponse
{
    public OperatorFilter Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required string Code { get; init; }
    public IReadOnlyList<OperatorFilterLookupDetailResponse> Details { get; init; } = [];
}
