namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPageDetailResponse
{
    public required int InformationPageId { get; init; }
    public required string Locale { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public required string Details { get; init; }
}
