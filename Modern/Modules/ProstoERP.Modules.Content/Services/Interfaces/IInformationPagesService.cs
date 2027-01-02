using ProstoERP.Contracts.Content.InformationPages;

namespace ProstoERP.Modules.Content.Services.Interfaces;

internal interface IInformationPagesService
{
    Task<IReadOnlyList<InformationPageResponse>> GetVisibleAsync(InformationPagesRequest request, CancellationToken token);
}
