using ProstoERP.Framework.Storage.Core.Options;
using ProstoERP.Framework.Storage.Interfaces;

namespace ProstoERP.Framework.Storage.FileStorage;

public class FileStorageManager(FileOption options) : IFileManager
{
    private static string Segment(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or ".." ||
            value.IndexOfAny(['/', '\\', ':']) >= 0 || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException(nameof(value));
        return value;
    }

    private string FilePath(string directory, string name) =>
        Path.Combine(options.UploadDirectory, Segment(directory), Segment(name));

    public async Task UploadAsync(string fileName, Stream stream, string organizationDirectory = "root")
    {
        var path = FilePath(organizationDirectory, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (stream.CanSeek) stream.Position = 0;
        await using var output = File.Create(path);
        await stream.CopyToAsync(output);
    }

    public async Task<MemoryStream> DownloadAsync(string fileName, string organizationDirectory = "root") =>
        new(await File.ReadAllBytesAsync(FilePath(organizationDirectory, fileName)));

    public string GetFileUri(string fileName, string prefixUrl) =>
        $"{prefixUrl.TrimEnd('/')}/{Uri.EscapeDataString(Segment(fileName))}";

    public void Delete(string fileName, string organizationDirectory = "root") =>
        File.Delete(FilePath(organizationDirectory, fileName));
}
