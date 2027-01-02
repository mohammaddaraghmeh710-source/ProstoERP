namespace ProstoERP.Framework.Storage.Core.Options;

public class FileOption
{
    public string UploadDirectory { get; set; } = "./";
    public string Url { get; set; } = string.Empty;
    public string DownloadRoute { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public bool UseDatabaseOption { get; set; }
}
