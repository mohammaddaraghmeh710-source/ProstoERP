using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Contexts;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public abstract class BaseRepository<TEntity>(ProstoERPDbContext context) where TEntity : class
{
    protected DbSet<TEntity> Entities { get; } = context.Set<TEntity>();
}
