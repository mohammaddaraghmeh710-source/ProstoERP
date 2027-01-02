namespace ProstoERP.Framework.Email.Core.Contracts;

public record MessageContract
{
    public List<string> To { set; get; } = null!;
    public string Subject { set; get; } = null!;
    public string Body { set; get; } = null!;
    public MemoryStream? Attachment { set; get; }
}
