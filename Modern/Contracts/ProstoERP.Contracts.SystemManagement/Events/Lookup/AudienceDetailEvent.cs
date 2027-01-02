namespace ProstoERP.Contracts.SystemManagement.Events.Lookup;

public sealed record AudienceDetailEvent(string Locale, string Name, bool IsDeleted);
