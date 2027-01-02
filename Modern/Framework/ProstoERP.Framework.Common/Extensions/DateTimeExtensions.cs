namespace ProstoERP.Framework.Common.Extensions;

public static class DateTimeExtensions
{
    private const string SystemDateFormat = "yyyy/MM/dd";
    private const string SystemDateTimeFormat = "yyyy/MM/dd HH:mm:ss";

    public static string ToSystemDate(this DateTime value)
        => value.ToString(SystemDateFormat);

    public static string ToSystemDate(this DateTime? value)
        => value?.ToString(SystemDateFormat) ?? string.Empty;

    public static string ToSystemDate(this DateOnly value)
        => value.ToString(SystemDateFormat);

    public static string ToSystemDate(this DateOnly? value)
        => value?.ToString(SystemDateFormat) ?? string.Empty;

    public static string ToSystemDateTime(this DateTime value)
        => value.ToString(SystemDateTimeFormat);

    public static string ToSystemDateTime(this DateTime? value)
        => value?.ToString(SystemDateTimeFormat) ?? string.Empty;

    public static string ToSystemDateTime(this DateTimeOffset value)
        => value.ToString(SystemDateTimeFormat);

    public static string ToSystemDateTime(this DateTimeOffset? value)
        => value?.ToString(SystemDateTimeFormat) ?? string.Empty;

    public static string ToSystemDate(this DateTimeOffset value)
        => value.ToString(SystemDateFormat);

}
