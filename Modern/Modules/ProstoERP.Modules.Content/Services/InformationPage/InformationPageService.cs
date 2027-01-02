using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Data.Grid;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using ProstoERP.Modules.Content.Services.InformationPage.Interfaces;
using Page = ProstoERP.Modules.Content.Core.Entities.InformationPageEntity.InformationPage;

namespace ProstoERP.Modules.Content.Services.InformationPage;

internal sealed class InformationPageService(IContentReadOnlyUnitOfWork readOnlyUnitOfWork, TimeProvider clock)
    : IInformationPageService
{
    private static readonly GridDefinition<Page> Grid = new()
    {
        UniqueKey = page => page.Id,
        OrderBy = query => query.OrderBy(page => page.ItemOrder),
        Search = search => page => page.InformationPageDetails.Any(detail =>
            detail.Title.Contains(search) || detail.Summary.Contains(search) || detail.Details.Contains(search)),
        Sorts = new Dictionary<string, Expression<Func<Page, object>>>
        {
            [nameof(Page.Id)] = page => page.Id,
            [nameof(Page.ItemOrder)] = page => page.ItemOrder,
            [nameof(InformationPageDetailResponse.Title)] = page =>
                page.InformationPageDetails.Select(detail => detail.Title).FirstOrDefault() ?? string.Empty
        },
        Filters = new Dictionary<(string, OperatorFilter), Func<JsonElement, Expression<Func<Page, bool>>>>
        {
            [(nameof(Page.ItemOrder), OperatorFilter.Equal)] = value =>
            {
                var order = value.GetInt32();
                return page => page.ItemOrder == order;
            }
        }
    };

    public async Task<BaseResponse<PagedResult<InformationPageContentResponse>>> GetAllAsync(
        InformationPageGridRequest request, EmployeePageAccess access, CancellationToken token = default)
    {
        // Use the same instant for the count and the page. The admin override applies only to role checks.
        var now = clock.GetUtcNow().UtcDateTime;
        Expression<Func<Page, bool>> visible = page =>
            access.ActiveBrandId > 0 && access.ActiveUserTypeId > 0 &&
            page.IsPublished && (page.Audience == "employees" || page.Audience == "all") &&
            page.InformationPageBrands.Any(link => link.BrandId == access.ActiveBrandId) &&
            (page.PublishMode == "immediate" ||
                (page.PublishMode == "scheduled" && page.StartUtc <= now && now < page.EndUtc)) &&
            (access.ActiveUserTypeId == 1 || page.AllUserTypes ||
                page.InformationPageRoles.Any(link => link.UserTypeId == access.ActiveUserTypeId));

        var result = await readOnlyUnitOfWork.InformationPageRepository
            .GetByIncludePagedResult<InformationPageContentResponse>(
                predicate: visible,
                request: request,
                definition: Grid,
                includes: query => query.Include(page => page.InformationPageDetails)
                    .Include(page => page.InformationPageBrands)
                    .Include(page => page.InformationPageRoles),
                token: token);

        return BaseResponse<PagedResult<InformationPageContentResponse>>.Success(result);
    }
}
