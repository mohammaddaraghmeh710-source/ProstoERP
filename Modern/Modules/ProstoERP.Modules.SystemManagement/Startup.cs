using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Modules.SystemManagement;

public sealed class Startup : IModularStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
    }

    public void Configure(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapGet("/diagnostics/time", (TimeProvider clock) => clock.GetUtcNow())
                .WithName("GetServerTime")
                .WithTags("System Management");
        }
    }
}
