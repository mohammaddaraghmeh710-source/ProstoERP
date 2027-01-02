using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Modules.Content.Persistence.Legacy;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IInformationPagesRepository
{
    Task<IReadOnlyList<InformationPageRow>> GetVisibleAsync(InformationPagesRequest request, CancellationToken token);
}
