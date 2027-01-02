namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;

public sealed record ShiftResponse
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required TimeOnly StartTime { get; init; }
    public required TimeOnly EndTime { get; init; }
    public required TimeOnly RamadanStartTime { get; init; }
    public required TimeOnly RamadanEndTime { get; init; }
    public IReadOnlyList<ShiftDetailResponse> Details { get; init; } = [];
}
