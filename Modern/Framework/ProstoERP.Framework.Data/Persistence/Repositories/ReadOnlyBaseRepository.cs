using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Grid;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public class ReadOnlyBaseRepository<TEntity>(ProstoERPReadOnlyDbContext context, MagicMapper mapper)
    : IReadOnlyRepository<TEntity> where TEntity : class
{
    protected IQueryable<TEntity> Entities => context.Set<TEntity>().AsNoTracking();

    public async Task<PagedResult<TResponse>> GetByIncludePagedResult<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request, GridDefinition<TEntity> definition,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        CancellationToken token = default)
    {
        var filtered = Entities.Where(predicate).ApplyGrid(request, definition);
        var page = filtered.Page(request);
        var total = await filtered.CountAsync(token);
        var rows = await Project<TResponse>(page, includes).ToListAsync(token);
        return new PagedResult<TResponse>(rows, total);
    }

    public async IAsyncEnumerable<TResponse> Export<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request, GridDefinition<TEntity> definition,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        var filtered = Entities.Where(predicate).ApplyGrid(request, definition);
        await foreach (var row in Project<TResponse>(filtered, includes).AsAsyncEnumerable().WithCancellation(token))
            yield return row;
    }

    public Task<TResponse?> GetSingleOrDefaultAsync<TResponse>(Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        CancellationToken token = default) =>
        Project<TResponse>(Entities.Where(predicate), includes).SingleOrDefaultAsync(token);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default) =>
        Entities.AnyAsync(predicate, token);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default) =>
        Entities.CountAsync(predicate, token);

    private IQueryable<TResponse> Project<TResponse>(IQueryable<TEntity> scoped,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes) =>
        mapper.ProjectTo<TResponse>(includes?.Invoke(scoped) ?? scoped);
}
