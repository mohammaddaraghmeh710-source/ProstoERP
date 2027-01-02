namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;

public sealed record JobTitleItemTypeDetailRequest(string Locale, string Name) : ILookupDetailRequest;
