using ProstoERP.Framework.Spreadsheet.Core.Contract;

namespace ProstoERP.Framework.Spreadsheet.Services.Interfaces;

public interface ISpreadsheetProvider
{
    MemoryStream ExportToXlsx(SpreadsheetContract contract);
}
