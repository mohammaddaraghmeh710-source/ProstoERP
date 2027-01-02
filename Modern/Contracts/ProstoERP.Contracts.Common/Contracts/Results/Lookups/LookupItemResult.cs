namespace ProstoERP.Contracts.Common.Contracts.Results.Lookups;

public record LookupItemResult
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public int? ParentId { get; init; }
    public IReadOnlyList<LookupDetailsResult> Details { get; init; } = [];
}
