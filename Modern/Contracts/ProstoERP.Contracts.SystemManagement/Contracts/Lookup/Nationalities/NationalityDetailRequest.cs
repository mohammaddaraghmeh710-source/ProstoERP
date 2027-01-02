namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;

public sealed record NationalityDetailRequest(string Locale, string Name) : ILookupDetailRequest;
