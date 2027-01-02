using ProstoERP.Contracts.SystemManagement.Enums;

namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record AudienceEvent : LookupEvent<AudienceEnum>
{
    public required string Code { get; init; }
    public required IReadOnlyList<AudienceDetailEvent> Details { get; init; }
}
