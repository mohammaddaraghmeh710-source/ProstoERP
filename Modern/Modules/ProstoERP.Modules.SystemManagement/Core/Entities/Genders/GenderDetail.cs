using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Genders;

public sealed class GenderDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<GenderDetailResponse>
{
    private string _locale = string.Empty;

    public int GenderId { get; set; }
    public Gender Gender { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<GenderDetail, GenderDetailResponse>();
        profile.CreateMap<GenderDetail, LookupDetailsResult>();
        profile.CreateMap<GenderDetailRequest, GenderDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<GenderDetail>();
        entity.ToTable("GenderDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.GenderId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.Gender.IsDeleted);
        entity.HasData(
            new GenderDetail { GenderId = 1, Locale = "ar", Name = "ذكر" },
            new GenderDetail { GenderId = 1, Locale = "en", Name = "Male" },
            new GenderDetail { GenderId = 2, Locale = "ar", Name = "أنثى" },
            new GenderDetail { GenderId = 2, Locale = "en", Name = "Female" });
    }
}
