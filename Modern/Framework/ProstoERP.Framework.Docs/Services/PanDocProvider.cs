using ProstoERP.Framework.Docs.Interfaces;
using ProstoERP.Framework.Docs.PanDoc;

namespace ProstoERP.Framework.Docs.Services;

public class PanDocProvider : IDocxProvider
{
    public async Task<string> ConvertDocToFile(MemoryStream file)
    {
        var pandocManager = new PanDocManager();
        return await pandocManager.ConvertAsync(file, "docx", "html5");
    }

    public async Task<MemoryStream> ConvertHtmlToDoc(MemoryStream file)
    {
        var pandocManager = new PanDocManager();
        return await pandocManager.ConvertToFileAsync(file, "html", "docx");
    }
}
