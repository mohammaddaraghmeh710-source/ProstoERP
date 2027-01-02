namespace ProstoERP.Framework.Spreadsheet.Core.Contract;

public class SpreadsheetContract
{
    public IDictionary<string, List<string>> Data { get; set; } = new Dictionary<string, List<string>>();
}
