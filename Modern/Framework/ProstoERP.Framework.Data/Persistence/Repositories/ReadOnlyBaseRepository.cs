using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Utilities;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public class ReadOnlyBaseRepository<TEntity>(ProstoERPReadOnlyDbContext context, MagicMapper mapper)
    : IReadOnlyRepository<TEntity> where TEntity : class
{
    private DbSet<TEntity> DbSet => context.Set<TEntity>();
    protected IQueryable<TEntity> Entities => DbSet.AsNoTracking();

    public async Task<PagedResult<TResponse>> GetByIncludePagedResult<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        CancellationToken token = default)
    {
        var filtered = Entities.Where(predicate).ApplyFilters(request, DbSet.EntityType);
        var page = filtered.ApplySorting(request.Sort, DbSet.EntityType, orderBy).ApplyPaging(request);
        var total = await filtered.CountAsync(token);
        var rows = await Project(page, includes, projection).ToListAsync(token);
        return new PagedResult<TResponse>(rows, total);
    }

    public async IAsyncEnumerable<TResponse> Export<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        var ordered = Entities.Where(predicate).ApplyFilters(request, DbSet.EntityType)
            .ApplySorting(request.Sort, DbSet.EntityType, orderBy);
        await foreach (var row in Project(ordered, includes, projection).AsAsyncEnumerable().WithCancellation(token))
            yield return row;
    }

    public Task<TResponse?> GetSingleOrDefaultAsync<TResponse>(Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        CancellationToken token = default) =>
        Project(Entities.Where(predicate), includes, projection).SingleOrDefaultAsync(token);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default) =>
        Entities.AnyAsync(predicate, token);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default) =>
        Entities.CountAsync(predicate, token);

    private IQueryable<TResponse> Project<TResponse>(IQueryable<TEntity> query,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes,
        Expression<Func<TEntity, TResponse>>? projection)
    {
        if (includes is not null) query = includes(query);
        return projection is null ? mapper.ProjectTo<TResponse>(query) : query.Select(projection);
    }
}
