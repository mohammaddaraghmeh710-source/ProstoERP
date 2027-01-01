using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Grid;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public abstract class ReadOnlyBaseRepository<TEntity>(ProstoERPReadOnlyDbContext context, MagicMapper mapper)
    where TEntity : class
{
    protected IQueryable<TEntity> Entities => context.Set<TEntity>().AsNoTracking();

    // Callers must apply authorization and ownership constraints before grid operations.
    protected async Task<PagedResult<TResponse>> GetPageAsync<TResponse>(IQueryable<TEntity> scopedQuery,
        DataGridRequest request, GridDefinition<TEntity> definition, CancellationToken cancellationToken)
    {
        var filtered = scopedQuery.ApplyGrid(request, definition);
        var total = await filtered.CountAsync(cancellationToken);
        var rows = await mapper.ProjectTo<TResponse>(filtered.Page(request)).ToListAsync(cancellationToken);
        return new PagedResult<TResponse>(rows, total);
    }

    protected IAsyncEnumerable<TResponse> Export<TResponse>(IQueryable<TEntity> scopedQuery,
        DataGridRequest request, GridDefinition<TEntity> definition) =>
        mapper.ProjectTo<TResponse>(scopedQuery.ApplyGrid(request, definition)).AsAsyncEnumerable();
}
