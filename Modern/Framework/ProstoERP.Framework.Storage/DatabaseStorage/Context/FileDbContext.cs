using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Storage.DatabaseStorage.Entities;

namespace ProstoERP.Framework.Storage.DatabaseStorage.Context;

public class FileDbContext : DbContext
{
    public FileDbContext(DbContextOptions<FileDbContext> options) : base(options)
    {
    }

    public DbSet<FileEntity> Files { get; set; }
}
