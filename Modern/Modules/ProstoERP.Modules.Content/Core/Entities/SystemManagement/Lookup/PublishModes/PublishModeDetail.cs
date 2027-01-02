using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.PublishModes;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;

public sealed class PublishModeDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<PublishModeDetailResponse>
{
    private string _locale = string.Empty;

    public PublishModeEnum PublishModeId { get; set; }
    public PublishMode PublishMode { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<PublishModeDetail, PublishModeDetailResponse>();
        profile.CreateMap<PublishModeDetail, LookupDetailsResult>();
        profile.CreateMap<PublishModeDetailEvent, PublishModeDetail>(MemberList.None);
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PublishModeDetail>();
        entity.ToTable("PublishModeDetails", ModulesSchemaConstants.Content);
        entity.HasKey(detail => new { detail.PublishModeId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.PublishMode.IsDeleted);
    }
}
