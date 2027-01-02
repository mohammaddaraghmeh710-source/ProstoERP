using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Framework.Data.Persistence.Interfaces;

public interface IReadOnlyRepository<TEntity> where TEntity : class
{
    Task<PagedResult<TResponse>> GetByIncludePagedResult<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        CancellationToken token = default);

    IAsyncEnumerable<TResponse> Export<TResponse>(
        Expression<Func<TEntity, bool>> predicate, DataGridRequest request,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        CancellationToken token = default);

    Task<TResponse?> GetSingleOrDefaultAsync<TResponse>(Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        Expression<Func<TEntity, TResponse>>? projection = null,
        CancellationToken token = default);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default);
    Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default);
}
