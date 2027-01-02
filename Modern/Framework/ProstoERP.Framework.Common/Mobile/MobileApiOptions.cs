namespace ProstoERP.Framework.Common.Mobile;

public sealed class MobileApiOptions
{
    public const string SectionName = "MobileApi";

    public bool AllowHttp { get; set; }
    public int IdleMinutes { get; set; }
}
