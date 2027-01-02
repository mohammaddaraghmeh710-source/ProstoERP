namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;

public sealed record GenderDetailRequest(string Locale, string Name) : ILookupDetailRequest;
