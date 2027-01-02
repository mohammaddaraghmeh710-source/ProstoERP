using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.ReCaptcha.Core.Contracts;
using ProstoERP.Framework.ReCaptcha.Interfaces;
using ProstoERP.Framework.ReCaptcha.Services;

namespace ProstoERP.Framework.ReCaptcha.Extensions;

public static class ServiceCollectionExtensions
{
    public const string SectionName = "ReCaptcha";

    /// <summary>
    ///     Registers Google reCAPTCHA v3 verification from the "ReCaptcha" configuration section.
    ///     See Security report case 07.
    /// </summary>
    public static IServiceCollection AddReCaptchaClient(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection(SectionName);
        var options = section.Get<ReCaptchaOptions>() ?? new ReCaptchaOptions();

        services.Configure<ReCaptchaOptions>(section);

        services.AddHttpClient("ReCaptcha", client =>
            {
                var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
                    ? "https://www.google.com/recaptcha/api/"
                    : options.BaseUrl;

                client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/");
                client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds > 0 ? options.TimeoutSeconds : 10);
            })
            .ConfigurePrimaryHttpMessageHandler(() =>
                !options.UseProxy || string.IsNullOrWhiteSpace(options.ProxyUrl)
                    ? new HttpClientHandler()
                    : new HttpClientHandler
                    {
                        Proxy = new WebProxy(options.ProxyUrl),
                        UseProxy = true
                    });

        services.AddScoped<IReCaptchaProvider, GoogleReCaptchaClient>();
        return services;
    }
}
