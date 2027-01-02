namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;

public sealed record ShiftRequest
{
    public required TimeOnly StartTime { get; init; }
    public required TimeOnly EndTime { get; init; }
    public required TimeOnly RamadanStartTime { get; init; }
    public required TimeOnly RamadanEndTime { get; init; }
    public required IReadOnlyList<ShiftDetailRequest> Details { get; init; }
}
