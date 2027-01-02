using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using ProstoERP.Framework.Storage.Core.Constants;
using ProstoERP.Framework.Storage.Interfaces;

namespace ProstoERP.Framework.Storage.Utilities;

public static class IFormFileUtilities
{
    private static readonly string[] suffixes = { "Bytes", "KB", "MB", "GB", "TB", "PB" };

    public static string GetFilename(this IFormFile file)
    {
        return ContentDispositionHeaderValue.Parse(
            file.ContentDisposition).FileName?.Trim('"') ?? file.FileName;
    }

    public static async Task<MemoryStream> GetFileStream(this IFormFile file)
    {
        var filestream = new MemoryStream();
        await file.CopyToAsync(filestream);
        filestream.Position = 0; // Reset position to beginning for reading
        return filestream;
    }

    public static async Task<byte[]> GetFileArray(this IFormFile file)
    {
        var filestream = new MemoryStream();
        await file.CopyToAsync(filestream);
        return filestream.ToArray();
    }

    public static string FormatSize(long bytes)
    {
        var counter = 0;
        decimal number = bytes;
        while (Math.Round(number / 1024) >= 1)
        {
            number = number / 1024;
            counter++;
        }

        return string.Format("{0:n1}{1}", number, suffixes[counter]);
    }

    public static async Task<string?> BuildFileBase64Async(
        this IFileManager fileManager,
        Guid? fileId,
        string? extension)
    {
        if (fileId is null || string.IsNullOrWhiteSpace(extension))
            return null;

        try
        {
            var normalizedExt = extension.StartsWith('.') ? extension : $".{extension}";
            var fileName = $"{fileId}{normalizedExt}";

            await using var stream = await fileManager.DownloadAsync(fileName);
            if (stream is null || stream.Length == 0)
                return null;

            stream.Position = 0;
            var bytes = stream.ToArray();
            var base64 = Convert.ToBase64String(bytes);

            var contentType = FileContentTypes.GetContentTypeFromExtension(normalizedExt)
                              ?? "application/octet-stream";

            return $"data:{contentType};base64,{base64}";
        }
        catch
        {
            return null;
        }
    }
}
