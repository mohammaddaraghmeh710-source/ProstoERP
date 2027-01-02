namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;

public sealed record ShiftDetailRequest(string Locale, string Name) : ILookupDetailRequest;
