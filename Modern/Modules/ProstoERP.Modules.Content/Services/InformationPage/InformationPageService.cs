using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using ProstoERP.Modules.Content.Services.InformationPage.Interfaces;
using MagicMapper = AutoMapper.IMapper;
using Page = ProstoERP.Modules.Content.Core.Entities.InformationPageEntity.InformationPage;

namespace ProstoERP.Modules.Content.Services.InformationPage;

internal sealed class InformationPageService(IContentReadOnlyUnitOfWork readOnlyUnitOfWork, MagicMapper mapper,
    TimeProvider clock)
    : IInformationPageService
{
    public async Task<BaseResponse<PagedResult<InformationPageContentResponse>>> GetAllAsync(
        InformationPageGridRequest request, EmployeePageAccess access, CancellationToken token = default)
    {
        // Use the same instant for the count and the page. The admin override applies only to role checks.
        var now = clock.GetUtcNow().UtcDateTime;
        Expression<Func<Page, bool>> predicate = page =>
            access.ActiveBrandId > 0 && access.ActiveUserTypeId > 0 &&
            page.IsPublished && page.PublishMode.IsActive && page.Audience.IsActive &&
            (page.AudienceId == AudienceEnum.Employees || page.AudienceId == AudienceEnum.All) &&
            page.InformationPageBrands.Any(link => link.BrandId == access.ActiveBrandId) &&
            (page.PublishModeId == PublishModeEnum.Immediate ||
                (page.PublishModeId == PublishModeEnum.Scheduled && page.StartUtc <= now && now < page.EndUtc)) &&
            (access.ActiveUserTypeId == 1 || page.AllUserTypes ||
                page.InformationPageRoles.Any(link => link.UserTypeId == access.ActiveUserTypeId));

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search;
            predicate = predicate.And(page => page.InformationPageDetails.Any(detail =>
                detail.Title.Contains(search) || detail.Summary.Contains(search) || detail.Details.Contains(search)))!;
        }

        var result = await readOnlyUnitOfWork.InformationPageRepository
            .GetByIncludePagedResult<InformationPageContentResponse>(
                predicate,
                request,
                orderBy: query => query.OrderBy(page => page.ItemOrder).ThenBy(page => page.Id),
                includes: query => query.Include(page => page.InformationPageDetails)
                    .Include(page => page.InformationPageBrands)
                    .Include(page => page.InformationPageRoles),
                projection: page => mapper.Map<InformationPageContentResponse>(page),
                token: token);

        return BaseResponse<PagedResult<InformationPageContentResponse>>.Success(result);
    }
}
