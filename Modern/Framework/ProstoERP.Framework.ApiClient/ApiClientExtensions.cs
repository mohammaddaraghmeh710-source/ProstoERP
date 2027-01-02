using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.ApiClient.Core.Options;
using ProstoERP.Framework.ApiClient.Services;
using ProstoERP.Framework.HttpClient;
using Refit;

namespace ProstoERP.Framework.ApiClient;

public static class ApiClientExtensions
{
    public static IServiceCollection AddProstoApiClient(this IServiceCollection services, ApiClientOption options)
    {
        var url = new Uri(options.Url, UriKind.Absolute);
        if (url.Scheme != Uri.UriSchemeHttps && !(url.Scheme == Uri.UriSchemeHttp && url.IsLoopback))
            throw new ArgumentException(nameof(options.Url));

        services.AddTransient<RequestLanguageHandler>();
        services.AddRefitClient<IContentModuleApi>()
            .ConfigureHttpClient(client => client.BaseAddress = url)
            .AddHttpMessageHandler<RequestLanguageHandler>();
        return services;
    }
}
