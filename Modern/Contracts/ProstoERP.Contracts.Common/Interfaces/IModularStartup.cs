using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ProstoERP.Contracts.Common.Interfaces;

public interface IModularStartup
{
    void ConfigureServices(IServiceCollection services, IConfiguration configuration);
    void Configure(WebApplication app) { }
}
