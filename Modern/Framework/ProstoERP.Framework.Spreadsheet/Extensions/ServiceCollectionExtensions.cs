using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Spreadsheet.Services;
using ProstoERP.Framework.Spreadsheet.Services.Interfaces;

namespace ProstoERP.Framework.Spreadsheet.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSpreadsheet(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<ISpreadsheetProvider, ClosedXmlProvider>();
        return services;
    }
}
