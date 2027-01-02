using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.DigitalSignature.Interfaces;
using ProstoERP.Framework.DigitalSignature.PdfDigitalSignature;

namespace ProstoERP.Framework.DigitalSignature.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDigitalSignature(this IServiceCollection services)
    {
        services.AddScoped<IDigitalSignatureProvider, PdfProvider>();
        return services;
    }
}
