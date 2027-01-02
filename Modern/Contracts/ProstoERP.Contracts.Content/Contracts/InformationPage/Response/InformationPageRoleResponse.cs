namespace ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

public sealed record InformationPageRoleResponse
{
    public required int InformationPageId { get; init; }
    public required int UserTypeId { get; init; }
}
