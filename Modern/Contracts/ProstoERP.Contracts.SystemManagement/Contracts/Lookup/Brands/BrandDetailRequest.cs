namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;

public sealed record BrandDetailRequest(string Locale, string Name) : ILookupDetailRequest;
