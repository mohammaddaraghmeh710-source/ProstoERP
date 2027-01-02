using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Modules.Content.Services.InformationPage;

internal sealed class LegacyInformationPageAdapter(IContentReadOnlyUnitOfWork unitOfWork, MagicMapper mapper)
{
    public async Task<IReadOnlyList<InformationPageResponse>> GetVisibleAsync(
        InformationPagesRequest request, CancellationToken token)
    {
        var pages = await unitOfWork.LegacyInformationPages.GetVisibleAsync(request, token);
        return mapper.Map<InformationPageResponse[]>(pages);
    }
}
