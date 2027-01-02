namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;

public sealed record UserStatusDetailRequest(string Locale, string Name) : ILookupDetailRequest;
