namespace ProstoERP.Framework.Common.Security.FileAccess;

public sealed class FileAccessOptions
{
    public const string SectionName = "FileAccess";
    public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromMinutes(15);
    public int MaxAttachmentsPerField { get; set; } = 20;
}
