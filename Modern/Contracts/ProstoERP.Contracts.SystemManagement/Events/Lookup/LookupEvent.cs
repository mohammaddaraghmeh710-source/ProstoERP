using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public abstract record LookupEvent<TKey> : IEvent
{
    public required TKey Id { get; init; }
    public required Guid ObjectKey { get; init; }
    public required bool IsActive { get; init; }
    public required bool IsDeleted { get; init; }
    public required long Revision { get; init; }
    public required Guid EventId { get; init; }
    public string Scope => "global";
    public string ChangeKind => IsDeleted ? "delete" : IsActive ? "upsert" : "deactivate";
}
