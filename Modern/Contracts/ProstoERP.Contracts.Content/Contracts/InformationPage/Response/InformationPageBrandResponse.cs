namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPageBrandResponse
{
    public required int InformationPageId { get; init; }
    public required int BrandId { get; init; }
}
