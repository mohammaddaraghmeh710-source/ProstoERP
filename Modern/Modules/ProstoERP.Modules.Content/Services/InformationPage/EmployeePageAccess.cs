namespace ProstoERP.Modules.Content.Services.InformationPage;

// Supply only from verified, current employee membership. Never bind from an HTTP request.
internal sealed record EmployeePageAccess(int ActiveBrandId, int ActiveUserTypeId);
