using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Contracts.Content.InformationPages;

// Only the authenticated session supplies UserID. The legacy route returns the full authorized list.
public sealed record InformationPagesRequest : DataGridRequest
{
    public int UserID { get; init; }
}
