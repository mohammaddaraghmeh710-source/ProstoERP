namespace ProstoERP.Framework.Storage.Interfaces;

public interface IFileManager
{
    Task UploadAsync(string fileName, Stream stream, string directory = "root");
    Task<MemoryStream> DownloadAsync(string fileName, string directory = "root");
    string GetFileUri(string fileName, string prefixUrl);
    void Delete(string fileName, string directory = "root");
}
