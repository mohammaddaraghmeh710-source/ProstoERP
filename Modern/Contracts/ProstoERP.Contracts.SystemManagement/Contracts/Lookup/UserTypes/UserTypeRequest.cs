namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;

public sealed record UserTypeRequest
{
    public required int SortOrder { get; init; }
    public required IReadOnlyList<UserTypeDetailRequest> Details { get; init; }
}
