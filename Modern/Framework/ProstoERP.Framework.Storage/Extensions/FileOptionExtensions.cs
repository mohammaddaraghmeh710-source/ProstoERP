using ProstoERP.Framework.Storage.Core.Constants;
using ProstoERP.Framework.Storage.Core.Options;
using ProstoERP.Framework.Storage.Interfaces;

namespace ProstoERP.Framework.Storage.Extensions;

public static class FileOptionExtensions
{
    /// <summary>
    ///     Builds a full file download URL by combining Url + DownloadRoute + fileId.
    ///     Returns null when fileId is null.
    /// </summary>
    public static string? BuildFileUrl(this FileOption options, Guid? fileId)
    {
        if (fileId is null)
            return null;

        var baseUrl = (options.Url ?? string.Empty).TrimEnd('/');
        var downloadRoute = (options.DownloadRoute ?? string.Empty).TrimStart('/').TrimEnd('/');

        return $"{baseUrl}/{downloadRoute}/{fileId}";
    }

    /// <summary>
    ///     Downloads a file via <see cref="IFileManager"/> and returns it as a base64 data-URI
    ///     (e.g. "data:image/png;base64,iVBOR...").
    ///     Returns null when <paramref name="fileId"/> or <paramref name="extension"/> is null,
    ///     or when the file cannot be downloaded.
    /// </summary>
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
