namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;

public sealed record BrandResponse
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<BrandDetailResponse> Details { get; init; } = [];
}
