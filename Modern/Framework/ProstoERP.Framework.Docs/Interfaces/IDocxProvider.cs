namespace ProstoERP.Framework.Docs.Interfaces;

public interface IDocxProvider
{
    Task<string> ConvertDocToFile(MemoryStream file);
    Task<MemoryStream> ConvertHtmlToDoc(MemoryStream file);
}
