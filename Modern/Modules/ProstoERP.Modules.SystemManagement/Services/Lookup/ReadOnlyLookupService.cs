using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Common.Services.Interfaces;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal abstract class ReadOnlyLookupService<TEntity, TKey, TDetail, TResult>(
    IReadOnlyRepository<TEntity> repository, IMapper mapper,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy,
    Expression<Func<TEntity, ICollection<TDetail>>> details,
    Func<string, Expression<Func<TEntity, bool>>> searchByName) : IReadOnlyLookupService<TResult>
    where TEntity : class, IBaseEntity<TKey>, ISoftDelete
    where TDetail : class, IDetails, ISoftDelete
    where TResult : class
{
    protected Expression<Func<TEntity, ICollection<TDetail>>> Details { get; } = details;

    protected IMapper Mapper { get; } = mapper;

    public async Task<BaseResponse<PagedResult<TResult>>> GetPagedResultAsync(
        DataGridRequest request, CancellationToken token = default)
    {
        Expression<Func<TEntity, bool>> predicate = row => true;
        if (!string.IsNullOrWhiteSpace(request.Search))
            predicate = searchByName(request.Search);

        var page = await repository.GetByIncludePagedResult<TResult>(predicate, request,
            orderBy: orderBy,
            includes: query => query.Include(Details),
            projection: row => Mapper.Map<TResult>(row), token: token);
        return BaseResponse<PagedResult<TResult>>.Success(page);
    }

    public async Task<BaseResponse<TResult>> GetByIdAsync(Guid objectKey, CancellationToken token = default)
    {
        // Editors need both languages. Retain tenant, parent and soft-delete filters.
        var result = await repository.GetSingleOrDefaultAsync<TResult>(row => row.ObjectKey == objectKey,
            includes: query => query.IgnoreQueryFilters([nameof(ILocalization)]).Include(Details),
            projection: row => Mapper.Map<TResult>(row), token: token);
        return result is null
            ? BaseResponse<TResult>.Error(SharedResource.LookupMissing)
            : BaseResponse<TResult>.Success(result);
    }
}
