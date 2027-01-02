namespace ProstoERP.Framework.Templates.Core.Contracts;

public class TemplateContext
{
    public bool UseEmptyLayout { get; set; }
    public string Title { get; set; } = null!;
    public string? SubTitle { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    public bool IsRtl { get; set; } = false;
    public IDictionary<string, object> ExtraProperties { get; set; } = new Dictionary<string, object>();
}
