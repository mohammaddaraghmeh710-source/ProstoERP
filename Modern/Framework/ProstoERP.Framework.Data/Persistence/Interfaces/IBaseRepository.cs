using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Framework.Data.Persistence.Interfaces;

public interface IBaseRepository<TEntity> where TEntity : class, ISoftDelete
{
    Task<TEntity?> GetSingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        CancellationToken token = default);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default);
    void Add(TEntity entity);
    void AddRange(IEnumerable<TEntity> entities);
    void Update(TEntity entity);
    void Delete(TEntity entity);
    void DeleteRange(IEnumerable<TEntity> entities);
}
