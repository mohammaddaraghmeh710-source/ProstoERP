using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using ProstoERP.Modules.Content.Services.Interfaces;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Modules.Content.Services;

internal sealed class InformationPagesService(IContentReadOnlyUnitOfWork unitOfWork, MagicMapper mapper)
    : IInformationPagesService
{
    public async Task<IReadOnlyList<InformationPageResponse>> GetVisibleAsync(
        InformationPagesRequest request, CancellationToken token)
    {
        var pages = await unitOfWork.InformationPages.GetVisibleAsync(request, token);
        return mapper.Map<InformationPageResponse[]>(pages);
    }
}
