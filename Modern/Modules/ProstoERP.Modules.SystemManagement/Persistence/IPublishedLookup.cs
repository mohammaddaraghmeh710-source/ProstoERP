using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Persistence;

public interface IPublishedLookup : ISoftDelete
{
    long Revision { get; set; }
    Guid EventId { get; set; }
}
