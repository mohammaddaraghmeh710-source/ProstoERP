using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Pdf.Services;
using ProstoERP.Framework.Pdf.Services.Interfaces;
using Wkhtmltopdf.NetCore;

namespace ProstoERP.Framework.Pdf.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWkhtmlToPdf(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IPdfProvider, WkhtmlToPdfProvider>();
        services.AddWkhtmltopdf();
        return services;
    }
}
