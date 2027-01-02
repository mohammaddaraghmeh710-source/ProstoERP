namespace ProstoERP.Contracts.Common.Contracts.Data;

public record DataGridRequest
{
    public const int MaxPageSize = 200;

    public int PageIndex { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public IReadOnlyList<SharedFilterRequest> Filter { get; init; } = [];
    public IReadOnlyList<SharedSortRequest> Sort { get; init; } = [];
    public string? Search { get; init; }
    public string? UiCulture { get; init; }
}
