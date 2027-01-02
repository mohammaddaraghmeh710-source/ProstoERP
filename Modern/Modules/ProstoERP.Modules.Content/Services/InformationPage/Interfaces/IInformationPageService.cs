using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;

namespace ProstoERP.Modules.Content.Services.InformationPage.Interfaces;

internal interface IInformationPageService
{
    Task<BaseResponse<PagedResult<InformationPageContentResponse>>> GetAllAsync(
        InformationPageGridRequest request, EmployeePageAccess access, CancellationToken token = default);
}
