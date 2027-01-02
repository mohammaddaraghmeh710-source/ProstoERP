using ProstoERP.Contracts.SystemManagement.Enums;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Audiences;

public sealed record AudienceResponse
{
    public AudienceEnum Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required string Code { get; init; }
    public IReadOnlyList<AudienceDetailResponse> Details { get; init; } = [];
}
