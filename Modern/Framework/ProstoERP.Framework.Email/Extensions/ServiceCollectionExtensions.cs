using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Email.Interfaces;
using ProstoERP.Framework.Email.SMTPClient;
using ProstoERP.Framework.Email.SMTPClient.Options;

namespace ProstoERP.Framework.Email.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSmtpEmailServerClient(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<SmtpClientOption>(options => config.GetSection("SMTPEmail").Bind(options));
        services.AddTransient<IEmailServer, SmtpClient>();
        return services;
    }
}
