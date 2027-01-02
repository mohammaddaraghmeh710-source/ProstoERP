namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup;

public interface ILookupDetailRequest
{
    string Locale { get; }
    string Name { get; }
}
