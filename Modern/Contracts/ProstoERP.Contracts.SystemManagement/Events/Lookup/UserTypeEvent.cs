namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record UserTypeEvent : LookupEvent<int>
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<UserTypeDetailEvent> Details { get; init; }
}
