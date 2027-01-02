namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;

public sealed class BrandRequestValidator : LookupRequestValidator<BrandRequest, BrandDetailRequest>
{
    public BrandRequestValidator() : base(request => request.Details)
    {
    }
}
