using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Audiences;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;

public sealed class AudienceDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<AudienceDetailResponse>
{
    private string _locale = string.Empty;

    public AudienceEnum AudienceId { get; set; }
    public Audience Audience { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<AudienceDetail, AudienceDetailResponse>();
        profile.CreateMap<AudienceDetail, LookupDetailsResult>();
        profile.CreateMap<AudienceDetailEvent, AudienceDetail>(MemberList.None);
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AudienceDetail>();
        entity.ToTable("AudienceDetails", ModulesSchemaConstants.Content);
        entity.HasKey(detail => new { detail.AudienceId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.Audience.IsDeleted);
    }
}
