namespace ProstoERP.Contracts.SystemManagement.Enums;

public static class PublishModeEnumExtensions
{
    public static int ToId(this PublishModeEnum value) =>
        Enum.IsDefined(value) ? (int)value : throw new ArgumentOutOfRangeException(nameof(value));

    public static PublishModeEnum ToPublishModeEnum(this int id) =>
        Enum.IsDefined((PublishModeEnum)id) ? (PublishModeEnum)id : throw new ArgumentOutOfRangeException(nameof(id));

    public static string ToCode(this PublishModeEnum value) => value switch
    {
        PublishModeEnum.Immediate => "immediate",
        PublishModeEnum.Scheduled => "scheduled",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static PublishModeEnum ToPublishModeEnum(this string code) => code switch
    {
        "immediate" => PublishModeEnum.Immediate,
        "scheduled" => PublishModeEnum.Scheduled,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };

    public static Guid ToGuid(this PublishModeEnum value) => value switch
    {
        PublishModeEnum.Immediate => new Guid("cb17b409-a9f4-5878-a3b8-101b786f42bf"),
        PublishModeEnum.Scheduled => new Guid("82ddef8d-4a2a-55ef-bfdc-f16ae7f1090b"),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static PublishModeEnum ToPublishModeEnum(this Guid key) =>
        key.TryToPublishModeEnum(out var value) ? value : throw new ArgumentOutOfRangeException(nameof(key));

    public static bool TryToPublishModeEnum(this Guid key, out PublishModeEnum value)
    {
        foreach (var candidate in Enum.GetValues<PublishModeEnum>())
        {
            if (candidate.ToGuid() != key) continue;
            value = candidate;
            return true;
        }

        value = default;
        return false;
    }
}
