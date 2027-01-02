namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;

public sealed record SystemGuideLevelDetailRequest(string Locale, string Name) : ILookupDetailRequest;
