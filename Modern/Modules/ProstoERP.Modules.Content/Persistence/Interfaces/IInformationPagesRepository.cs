using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Modules.Content.Core;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IInformationPagesRepository
{
    Task<IReadOnlyList<InformationPage>> GetVisibleAsync(InformationPagesRequest request, CancellationToken token);
}
