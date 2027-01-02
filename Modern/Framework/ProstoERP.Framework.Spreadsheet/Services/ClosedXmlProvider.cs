using ClosedXML.Excel;
using System.Globalization;
using ProstoERP.Framework.Spreadsheet.Core.Contract;
using ProstoERP.Framework.Spreadsheet.Services.Interfaces;

namespace ProstoERP.Framework.Spreadsheet.Services;

public class ClosedXmlProvider : ISpreadsheetProvider
{
    public MemoryStream ExportToXlsx(SpreadsheetContract contract)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");

        var col = 1;
        foreach (var keyValue in contract.Data)
        {
            worksheet.Cell(1, col).Value = keyValue.Key;
            var row = 2;
            foreach (var item in keyValue.Value)
            {
                worksheet.Cell(row, col).Value = item;
                row++;
            }
            col++;
        }

        if (CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft) worksheet.RightToLeft = true;

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return stream;
    }
}
