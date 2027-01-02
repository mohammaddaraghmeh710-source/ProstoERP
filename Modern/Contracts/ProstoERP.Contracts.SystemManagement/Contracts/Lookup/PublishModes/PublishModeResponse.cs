using ProstoERP.Contracts.SystemManagement.Enums;

namespace ProstoERP.Contracts.SystemManagement.Contracts.Lookup.PublishModes;

public sealed record PublishModeResponse
{
    public PublishModeEnum Id { get; init; }
    public Guid ObjectKey { get; init; }
    public bool IsActive { get; init; }
    public string Name { get; init; } = string.Empty;
    public required string Code { get; init; }
    public IReadOnlyList<PublishModeDetailResponse> Details { get; init; } = [];
}
