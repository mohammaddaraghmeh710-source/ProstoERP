using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.UnitOfWork;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Persistence.UnitOfWork;

internal sealed class ContentReadOnlyUnitOfWork(ProstoERPReadOnlyDbContext context,
    IInformationPagesRepository informationPages) : ReadOnlyUnitOfWork(context), IContentReadOnlyUnitOfWork
{
    public IInformationPagesRepository InformationPages { get; } = informationPages;
}
