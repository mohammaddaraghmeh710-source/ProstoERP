using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Framework.Data.Persistence.UnitOfWork;

public abstract class ReadOnlyUnitOfWork(ProstoERPReadOnlyDbContext context) : IReadOnlyUnitOfWork
{
    protected ProstoERPReadOnlyDbContext Context { get; } = context;
}
