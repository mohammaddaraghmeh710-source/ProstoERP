using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Brands;

public sealed class BrandDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<BrandDetailResponse>
{
    private string _locale = string.Empty;

    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<BrandDetail, BrandDetailResponse>();
        profile.CreateMap<BrandDetail, LookupDetailsResult>();
        profile.CreateMap<BrandDetail, BrandDetailEvent>();
        profile.CreateMap<BrandDetailRequest, BrandDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<BrandDetail>();
        entity.ToTable("BrandDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.BrandId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.Brand.IsDeleted);
        entity.HasData(
            new BrandDetail { BrandId = 29, Locale = "ar", Name = "بروستو" },
            new BrandDetail { BrandId = 29, Locale = "en", Name = "Prosto" },
            new BrandDetail { BrandId = 113, Locale = "ar", Name = "شيش" },
            new BrandDetail { BrandId = 113, Locale = "en", Name = "Shish" });
    }
}
