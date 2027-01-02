using ProstoERP.Framework.Data.Contexts;
using WriteUnitOfWork = ProstoERP.Framework.Data.Persistence.UnitOfWork.UnitOfWork;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Persistence.UnitOfWork;

internal sealed class ContentUnitOfWork(ProstoERPDbContext context) : WriteUnitOfWork(context), IContentUnitOfWork;
