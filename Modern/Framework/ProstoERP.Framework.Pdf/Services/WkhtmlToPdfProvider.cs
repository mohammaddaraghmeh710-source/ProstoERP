using ProstoERP.Framework.Pdf.Services.Interfaces;
using Wkhtmltopdf.NetCore;
using Wkhtmltopdf.NetCore.Options;

namespace ProstoERP.Framework.Pdf.Services;

public class WkhtmlToPdfProvider : IPdfProvider
{
    private readonly IGeneratePdf _generatePdf;

    public WkhtmlToPdfProvider(IGeneratePdf generatePdf)
    {
        _generatePdf = generatePdf;
    }

    public Task<MemoryStream> ConvertPreviewToPdfAsync(string html, bool landscape = false, CancellationToken cancellationToken = default) =>
        RestrictedPdfPreviewRenderer.RenderAsync(html, landscape, cancellationToken);

    public MemoryStream ConvertToPdf(string html, bool landscape = false)
    {
        _generatePdf.SetConvertOptions(new ConvertOptions
        {
            PageSize = Size.A4,
            PageOrientation = landscape ? Orientation.Landscape : Orientation.Portrait,
            PageMargins = new Margins { Top = 5, Bottom = 0, Left = 0, Right = 0 },
            EnableForms = true,
            HeaderHtml = null,
            FooterHtml = null,
            FooterSpacing = null
        });

        var pdf = _generatePdf.GetPDF(html);
        return new MemoryStream(pdf);
    }
}
