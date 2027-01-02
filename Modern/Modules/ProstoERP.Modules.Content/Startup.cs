using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Contracts.Content.InformationPages.Validators;
using ProstoERP.Modules.Content.Endpoints;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using ProstoERP.Modules.Content.Persistence.Repositories;
using ProstoERP.Modules.Content.Persistence.UnitOfWork;
using ProstoERP.Modules.Content.Services;
using ProstoERP.Modules.Content.Services.Interfaces;

namespace ProstoERP.Modules.Content;

public sealed class Startup : IModularStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IValidator<InformationPagesRequest>, InformationPagesRequestValidator>();
        services.AddScoped<IInformationPagesRepository, InformationPagesRepository>();
        services.AddScoped<IContentUnitOfWork, ContentUnitOfWork>();
        services.AddScoped<IContentReadOnlyUnitOfWork, ContentReadOnlyUnitOfWork>();
        services.AddScoped<IInformationPagesService, InformationPagesService>();
    }

    public void Configure(WebApplication app) => app.MapInformationPages();
}
