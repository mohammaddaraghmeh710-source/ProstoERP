using System.ComponentModel.DataAnnotations.Schema;

namespace ProstoERP.Framework.Storage.DatabaseStorage.Entities;

[Table("Files")]
public class FileEntity
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
    public DateTimeOffset? CreatedOn { get; set; }
}
