using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Communication;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Modules.SystemManagement.Core.Entities.Audiences;
using ProstoERP.Modules.SystemManagement.Core.Entities.Brands;
using ProstoERP.Modules.SystemManagement.Core.Entities.PublishModes;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;
using ProstoERP.Modules.SystemManagement.Persistence;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence.UnitOfWorks;
using ProstoERP.Modules.SystemManagement.Services.Lookup;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement;

public sealed class Startup : IModularStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IESBClient, ScopedEsbClient>();
        services.AddScoped<ISystemManagementUnitOfWork, SystemManagementUnitOfWork>();
        services.AddScoped<ISystemManagementReadOnlyUnitOfWork, SystemManagementReadOnlyUnitOfWork>();
        services.AddScoped<ILookupPublisher, LookupPublisher<Brand, int, BrandDetail, BrandEvent>>();
        services.AddScoped<ILookupPublisher, LookupPublisher<UserType, int, UserTypeDetail, UserTypeEvent>>();
        services.AddScoped<ILookupPublisher, LookupPublisher<PublishMode, PublishModeEnum, PublishModeDetail, PublishModeEvent>>();
        services.AddScoped<ILookupPublisher, LookupPublisher<Audience, AudienceEnum, AudienceDetail, AudienceEvent>>();
        services.AddHttpContextAccessor();
        foreach (var validator in AssemblyScanner.FindValidatorsInAssembly(typeof(LookupGridRequest).Assembly))
            services.AddScoped(validator.InterfaceType, validator.ValidatorType);

        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<IUserTypeService, UserTypeService>();
        services.AddScoped<IUserStatusService, UserStatusService>();
        services.AddScoped<IGenderService, GenderService>();
        services.AddScoped<INationalityService, NationalityService>();
        services.AddScoped<IJobTitleItemTypeService, JobTitleItemTypeService>();
        services.AddScoped<IShiftService, ShiftService>();
        services.AddScoped<ISystemGuideLevelService, SystemGuideLevelService>();
        services.AddScoped<IPublishModeService, PublishModeService>();
        services.AddScoped<IAudienceService, AudienceService>();
        services.AddScoped<ISortDirectionLookupService, SortDirectionLookupService>();
        services.AddScoped<IOperatorFilterLookupService, OperatorFilterLookupService>();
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
