namespace ProstoERP.Contracts.SystemManagement.Enums;

public static class AudienceEnumExtensions
{
    public static int ToId(this AudienceEnum value) =>
        Enum.IsDefined(value) ? (int)value : throw new ArgumentOutOfRangeException(nameof(value));

    public static AudienceEnum ToAudienceEnum(this int id) =>
        Enum.IsDefined((AudienceEnum)id) ? (AudienceEnum)id : throw new ArgumentOutOfRangeException(nameof(id));

    public static string ToCode(this AudienceEnum value) => value switch
    {
        AudienceEnum.Employees => "employees",
        AudienceEnum.Customers => "customers",
        AudienceEnum.All => "all",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static AudienceEnum ToAudienceEnum(this string code) => code switch
    {
        "employees" => AudienceEnum.Employees,
        "customers" => AudienceEnum.Customers,
        "all" => AudienceEnum.All,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };

    public static Guid ToGuid(this AudienceEnum value) => value switch
    {
        AudienceEnum.Employees => new Guid("f922fe82-ab22-5648-b022-122b90fe9bb1"),
        AudienceEnum.Customers => new Guid("2d83a5ae-54d8-58ba-b15e-6114075985bf"),
        AudienceEnum.All => new Guid("cbd585b7-cd65-504f-9fcc-1ab3ef453ddb"),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static AudienceEnum ToAudienceEnum(this Guid key) =>
        key.TryToAudienceEnum(out var value) ? value : throw new ArgumentOutOfRangeException(nameof(key));

    public static bool TryToAudienceEnum(this Guid key, out AudienceEnum value)
    {
        foreach (var candidate in Enum.GetValues<AudienceEnum>())
        {
            if (candidate.ToGuid() != key) continue;
            value = candidate;
            return true;
        }

        value = default;
        return false;
    }
}
