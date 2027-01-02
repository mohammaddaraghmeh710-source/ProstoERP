namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record BrandDetailEvent(string Locale, string Name, bool IsDeleted);
