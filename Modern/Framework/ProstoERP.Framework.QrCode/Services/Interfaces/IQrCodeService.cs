using ProstoERP.Framework.QrCode.Core.Contracts;

namespace ProstoERP.Framework.QrCode.Services.Interfaces;

public interface IQrCodeService
{
    QrCodeResponse Generate(QrCodeRequest request);
}
