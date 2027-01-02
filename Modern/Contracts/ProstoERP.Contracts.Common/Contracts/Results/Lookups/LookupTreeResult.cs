namespace ProstoERP.Contracts.Common.Contracts.Results.Lookups;

public sealed record LookupTreeResult : LookupItemResult
{
    public IReadOnlyList<LookupItemResult> Children { get; init; } = [];
}
