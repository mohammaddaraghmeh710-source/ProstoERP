namespace ProstoERP.Framework.Templates.Core.Contracts;

public class TableTemplateData
{
    public List<string> Headers { get; set; } = [];
    public List<List<string>> Rows { get; set; } = [];
    public Dictionary<string, object> Summary { get; set; } = [];
    public List<string> Notes { get; set; } = [];
    public string? GroupBy { get; set; }
}
