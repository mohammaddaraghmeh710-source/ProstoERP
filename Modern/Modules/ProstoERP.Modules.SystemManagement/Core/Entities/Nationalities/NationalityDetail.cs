using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Nationalities;

public sealed class NationalityDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<NationalityDetailResponse>
{
    private string _locale = string.Empty;

    public int NationalityId { get; set; }
    public Nationality Nationality { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<NationalityDetail, NationalityDetailResponse>();
        profile.CreateMap<NationalityDetail, LookupDetailsResult>();
        profile.CreateMap<NationalityDetailRequest, NationalityDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<NationalityDetail>();
        entity.ToTable("NationalityDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.NationalityId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.Nationality.IsDeleted);
        entity.HasData(
            new NationalityDetail { NationalityId = 1, Locale = "ar", Name = "أردني" },
            new NationalityDetail { NationalityId = 1, Locale = "en", Name = "Jordanian" },
            new NationalityDetail { NationalityId = 2, Locale = "ar", Name = "سعودي" },
            new NationalityDetail { NationalityId = 2, Locale = "en", Name = "Saudi" },
            new NationalityDetail { NationalityId = 3, Locale = "ar", Name = "إماراتي" },
            new NationalityDetail { NationalityId = 3, Locale = "en", Name = "Emirati" },
            new NationalityDetail { NationalityId = 4, Locale = "ar", Name = "كويتي" },
            new NationalityDetail { NationalityId = 4, Locale = "en", Name = "Kuwaiti" },
            new NationalityDetail { NationalityId = 5, Locale = "ar", Name = "قطري" },
            new NationalityDetail { NationalityId = 5, Locale = "en", Name = "Qatari" },
            new NationalityDetail { NationalityId = 6, Locale = "ar", Name = "بحريني" },
            new NationalityDetail { NationalityId = 6, Locale = "en", Name = "Bahraini" },
            new NationalityDetail { NationalityId = 7, Locale = "ar", Name = "عُماني" },
            new NationalityDetail { NationalityId = 7, Locale = "en", Name = "Omani" },
            new NationalityDetail { NationalityId = 8, Locale = "ar", Name = "مصري" },
            new NationalityDetail { NationalityId = 8, Locale = "en", Name = "Egyptian" },
            new NationalityDetail { NationalityId = 9, Locale = "ar", Name = "سوري" },
            new NationalityDetail { NationalityId = 9, Locale = "en", Name = "Syrian" },
            new NationalityDetail { NationalityId = 10, Locale = "ar", Name = "لبناني" },
            new NationalityDetail { NationalityId = 10, Locale = "en", Name = "Lebanese" },
            new NationalityDetail { NationalityId = 11, Locale = "ar", Name = "فلسطيني" },
            new NationalityDetail { NationalityId = 11, Locale = "en", Name = "Palestinian" },
            new NationalityDetail { NationalityId = 12, Locale = "ar", Name = "عراقي" },
            new NationalityDetail { NationalityId = 12, Locale = "en", Name = "Iraqi" },
            new NationalityDetail { NationalityId = 13, Locale = "ar", Name = "يمني" },
            new NationalityDetail { NationalityId = 13, Locale = "en", Name = "Yemeni" });
    }
}
