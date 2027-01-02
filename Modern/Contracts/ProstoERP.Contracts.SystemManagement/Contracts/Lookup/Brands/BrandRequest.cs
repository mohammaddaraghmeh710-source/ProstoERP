namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;

public sealed record BrandRequest
{
    public required IReadOnlyList<BrandDetailRequest> Details { get; init; }
}
