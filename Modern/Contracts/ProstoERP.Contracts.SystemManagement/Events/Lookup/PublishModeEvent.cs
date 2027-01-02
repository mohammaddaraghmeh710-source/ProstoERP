using ProstoERP.Contracts.SystemManagement.Enums;

namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record PublishModeEvent : LookupEvent<PublishModeEnum>
{
    public required string Code { get; init; }
    public required IReadOnlyList<PublishModeDetailEvent> Details { get; init; }
}
