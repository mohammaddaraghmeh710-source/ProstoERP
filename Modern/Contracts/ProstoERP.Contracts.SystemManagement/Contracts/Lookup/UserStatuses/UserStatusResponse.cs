namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;

public sealed record UserStatusResponse
{
    public int Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required int SortOrder { get; init; }
    public IReadOnlyList<UserStatusDetailResponse> Details { get; init; } = [];
}
