using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.SystemGuideLevels;

public sealed class SystemGuideLevelDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<SystemGuideLevelDetailResponse>
{
    private string _locale = string.Empty;

    public int SystemGuideLevelId { get; set; }
    public SystemGuideLevel SystemGuideLevel { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<SystemGuideLevelDetail, SystemGuideLevelDetailResponse>();
        profile.CreateMap<SystemGuideLevelDetail, LookupDetailsResult>();
        profile.CreateMap<SystemGuideLevelDetailRequest, SystemGuideLevelDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SystemGuideLevelDetail>();
        entity.ToTable("SystemGuideLevelDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.SystemGuideLevelId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.SystemGuideLevel.IsDeleted);
        entity.HasData(
            new SystemGuideLevelDetail { SystemGuideLevelId = 3, Locale = "ar", Name = "1" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 3, Locale = "en", Name = "1" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 4, Locale = "ar", Name = "2" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 4, Locale = "en", Name = "2" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 5, Locale = "ar", Name = "3" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 5, Locale = "en", Name = "3" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 6, Locale = "ar", Name = "4" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 6, Locale = "en", Name = "4" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 7, Locale = "ar", Name = "5" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 7, Locale = "en", Name = "5" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 58, Locale = "ar", Name = "6" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 58, Locale = "en", Name = "6" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 59, Locale = "ar", Name = "مدير وردية" },
            new SystemGuideLevelDetail { SystemGuideLevelId = 59, Locale = "en", Name = "مدير وردية" });
    }
}
