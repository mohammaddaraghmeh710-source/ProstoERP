namespace ProstoERP.Framework.Pdf.Services.Interfaces;

public interface IPdfProvider
{
    Task<MemoryStream> ConvertPreviewToPdfAsync(string html, bool landscape = false, CancellationToken cancellationToken = default);
    MemoryStream ConvertToPdf(string html, bool landscape = false);
}
