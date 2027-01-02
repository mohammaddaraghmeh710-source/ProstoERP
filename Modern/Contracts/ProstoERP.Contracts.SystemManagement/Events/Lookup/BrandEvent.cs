namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record BrandEvent : LookupEvent<int>
{
    public required IReadOnlyList<BrandDetailEvent> Details { get; init; }
}
