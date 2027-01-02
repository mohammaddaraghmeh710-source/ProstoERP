namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;

public sealed record UserTypeDetailRequest(string Locale, string Name) : ILookupDetailRequest;
