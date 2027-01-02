using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.QrCode.Services;
using ProstoERP.Framework.QrCode.Services.Interfaces;

namespace ProstoERP.Framework.QrCode.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddQrCodeService(this IServiceCollection services)
    {
        services.AddTransient<IQrCodeService, QrCodeService>();
        return services;
    }
}
