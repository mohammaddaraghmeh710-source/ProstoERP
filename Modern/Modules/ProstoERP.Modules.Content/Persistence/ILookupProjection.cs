namespace ProstoERP.Modules.Content.Persistence;

public interface ILookupProjection
{
    long Revision { get; set; }
    Guid EventId { get; set; }
}
