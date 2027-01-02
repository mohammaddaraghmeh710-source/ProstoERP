using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IContentReadOnlyUnitOfWork : IReadOnlyUnitOfWork
{
    IInformationPagesRepository InformationPages { get; }
}
