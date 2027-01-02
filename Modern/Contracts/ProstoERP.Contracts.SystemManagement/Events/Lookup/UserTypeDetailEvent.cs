namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record UserTypeDetailEvent(string Locale, string Name, bool IsDeleted);
