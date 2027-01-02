using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using ProstoERP.Modules.Content.Persistence.Repositories;
using ProstoERP.Modules.Content.Persistence.UnitOfWorks;
using ProstoERP.Modules.Content.Services.InformationPage;
using ProstoERP.Modules.Content.Services.InformationPage.Interfaces;

namespace ProstoERP.Modules.Content;

public sealed class Startup : IModularStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        foreach (var validator in AssemblyScanner.FindValidatorsInAssembly(typeof(InformationPagesRequest).Assembly))
            services.AddScoped(validator.InterfaceType, validator.ValidatorType);

        services.AddScoped<IEventHandler<BrandEvent>, BrandEventHandler>();
        services.AddScoped<IEventHandler<UserTypeEvent>, UserTypeEventHandler>();
        services.AddScoped<IEventHandler<PublishModeEvent>, PublishModeEventHandler>();
        services.AddScoped<IEventHandler<AudienceEvent>, AudienceEventHandler>();
        services.AddScoped<IInformationPagesRepository, InformationPagesRepository>();
        services.AddScoped<IContentUnitOfWork, ContentUnitOfWork>();
        services.AddScoped<IContentReadOnlyUnitOfWork, ContentReadOnlyUnitOfWork>();
        services.AddScoped<LegacyInformationPageAdapter>();
        services.AddScoped<IInformationPageService, InformationPageService>();
    }
}
