using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Shifts;

public sealed class ShiftDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<ShiftDetailResponse>
{
    private string _locale = string.Empty;

    public int ShiftId { get; set; }
    public Shift Shift { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<ShiftDetail, ShiftDetailResponse>();
        profile.CreateMap<ShiftDetail, LookupDetailsResult>();
        profile.CreateMap<ShiftDetailRequest, ShiftDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ShiftDetail>();
        entity.ToTable("ShiftDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.ShiftId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.Shift.IsDeleted);
        entity.HasData(
            new ShiftDetail { ShiftId = 1, Locale = "ar", Name = "الوردية  الاولى" },
            new ShiftDetail { ShiftId = 1, Locale = "en", Name = "Shift 1" },
            new ShiftDetail { ShiftId = 2, Locale = "ar", Name = "الوردية الثانية" },
            new ShiftDetail { ShiftId = 2, Locale = "en", Name = "Shift 2" },
            new ShiftDetail { ShiftId = 3, Locale = "ar", Name = "الوردية  الثالثة" },
            new ShiftDetail { ShiftId = 3, Locale = "en", Name = "Shift 3" });
    }
}
