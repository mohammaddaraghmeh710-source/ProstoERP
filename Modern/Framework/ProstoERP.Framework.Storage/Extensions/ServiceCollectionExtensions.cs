using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Storage.Core.Options;
using ProstoERP.Framework.Storage.DatabaseStorage;
using ProstoERP.Framework.Storage.FileStorage;
using ProstoERP.Framework.Storage.Interfaces;

namespace ProstoERP.Framework.Storage.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFileManager(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<FileOption>(options => config.GetSection("Storage").Bind(options));
        var option = new FileOption();
        var section = config.GetSection("Storage");
        section.Bind(option);
        if (option.UseDatabaseOption)
            services.AddScoped<IFileManager>(_ => new DatabaseFileManager(option));
        else
            services.AddScoped<IFileManager>(_ => new FileStorageManager(option));

        return services;
    }
}
