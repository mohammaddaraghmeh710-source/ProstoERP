namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;

public sealed record UserStatusRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<UserStatusDetailRequest> Details { get; init; }
}
