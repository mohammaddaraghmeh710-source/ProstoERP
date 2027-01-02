using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public class BaseRepository<TEntity>(ProstoERPDbContext context) : IBaseRepository<TEntity>
    where TEntity : class, ISoftDelete
{
    protected DbSet<TEntity> Entities => context.Set<TEntity>();

    public Task<TEntity?> GetSingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
        CancellationToken token = default)
    {
        var scoped = Entities.AsTracking().Where(predicate);
        return (includes?.Invoke(scoped) ?? scoped).SingleOrDefaultAsync(token);
    }

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken token = default) =>
        Entities.AnyAsync(predicate, token);

    public void Add(TEntity entity) => Entities.Add(entity);
    public void AddRange(IEnumerable<TEntity> entities) => Entities.AddRange(entities);

    // Update only an authorized row loaded by this unit of work. Preserve original concurrency values.
    public void Update(TEntity entity)
    {
        EnsureTracked(entity);
        context.Entry(entity).DetectChanges();
    }

    public void Delete(TEntity entity)
    {
        EnsureTracked(entity);
        entity.IsDeleted = true;
    }

    public void DeleteRange(IEnumerable<TEntity> entities)
    {
        foreach (var entity in entities) Delete(entity);
    }

    private void EnsureTracked(TEntity entity)
    {
        if (context.Entry(entity).State is not (EntityState.Unchanged or EntityState.Modified))
            throw new InvalidOperationException("Load the entity through the current write unit of work first.");
    }
}
