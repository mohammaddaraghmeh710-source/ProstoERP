using ProstoERP.Framework.QrCode.Core.Contracts;
using ProstoERP.Framework.QrCode.Services.Interfaces;
using QRCoder;
using QRCoder.Exceptions;

namespace ProstoERP.Framework.QrCode.Services;

public class QrCodeService : IQrCodeService
{
    private static readonly QRCodeGenerator.ECCLevel[] EccFallbackOrder =
    [
        QRCodeGenerator.ECCLevel.H,
        QRCodeGenerator.ECCLevel.M,
        QRCodeGenerator.ECCLevel.Q,
        QRCodeGenerator.ECCLevel.L
    ];

    public QrCodeResponse Generate(QrCodeRequest request)
    {
        using var qrGenerator = new QRCodeGenerator();

        DataTooLongException? lastException = null;
        foreach (var eccLevel in EccFallbackOrder)
        {
            try
            {
                var qrCodeData = qrGenerator.CreateQrCode(request.Data, eccLevel);
                using var qrCode = new PngByteQRCode(qrCodeData);
                var qrCodeBytes = qrCode.GetGraphic(10);

                return new QrCodeResponse
                {
                    Base64 = Convert.ToBase64String(qrCodeBytes)
                };
            }
            catch (DataTooLongException ex)
            {
                lastException = ex;
            }
        }

        if (lastException is not null)
            throw lastException;

        throw new InvalidOperationException("The given payload exceeds the maximum QR code size.");
    }
}
