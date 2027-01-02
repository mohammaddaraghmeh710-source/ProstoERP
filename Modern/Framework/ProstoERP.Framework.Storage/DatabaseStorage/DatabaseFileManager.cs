using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Storage.Core.Options;
using ProstoERP.Framework.Storage.DatabaseStorage.Context;
using ProstoERP.Framework.Storage.DatabaseStorage.Entities;
using ProstoERP.Framework.Storage.Interfaces;

namespace ProstoERP.Framework.Storage.DatabaseStorage;

public class DatabaseFileManager : IFileManager, IDisposable
{
    private readonly FileDbContext _context;

    public DatabaseFileManager(FileOption options)
    {
        var builder = new DbContextOptionsBuilder<FileDbContext>();
        builder.UseSqlServer(options.ConnectionString);
        _context = new FileDbContext(builder.Options);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    public async Task UploadAsync(string fileName, Stream stream, string directory = "root")
    {
        stream.Seek(0, SeekOrigin.Begin);
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);
        memoryStream.Seek(0, SeekOrigin.Begin);
        ;

        var existingFile = await _context.Files
            .FirstOrDefaultAsync(f => f.FileName == fileName);

        if (existingFile != null)
        {
            existingFile.Content = memoryStream.ToArray();
            existingFile.CreatedOn = DateTimeOffset.UtcNow;
        }
        else
        {
            var newFile = new FileEntity
            {
                Id = Guid.NewGuid(),
                FileName = fileName,
                Content = memoryStream.ToArray(),
                CreatedOn = DateTimeOffset.UtcNow
            };

            await _context.Files.AddAsync(newFile);
        }

        await _context.SaveChangesAsync();
    }

    public async Task<MemoryStream> DownloadAsync(string fileName, string directory = "root")
    {
        var file = await _context.Files
            .FirstOrDefaultAsync(f => f.FileName == fileName);

        if (file == null)
            throw new FileNotFoundException($"File '{fileName}' not found.");

        return new MemoryStream(file.Content);
    }

    public string GetFileUri(string fileName, string prefixUrl)
    {
        return $"{prefixUrl.TrimEnd('/')}/{Uri.EscapeDataString(fileName)}";
    }

    public void Delete(string fileName, string directory = "root")
    {
        var file = _context.Files
            .FirstOrDefault(f => f.FileName == fileName);

        if (file != null)
        {
            _context.Files.Remove(file);
            _context.SaveChanges();
        }
    }
}
