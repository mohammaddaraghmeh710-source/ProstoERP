using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;

public sealed class UserTypeDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<UserTypeDetailResponse>
{
    private string _locale = string.Empty;

    public int UserTypeId { get; set; }
    public UserType UserType { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<UserTypeDetail, UserTypeDetailResponse>();
        profile.CreateMap<UserTypeDetail, LookupDetailsResult>();
        profile.CreateMap<UserTypeDetail, UserTypeDetailEvent>();
        profile.CreateMap<UserTypeDetailRequest, UserTypeDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserTypeDetail>();
        entity.ToTable("UserTypeDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.UserTypeId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.UserType.IsDeleted);
        entity.HasData(
            new UserTypeDetail { UserTypeId = 1, Locale = "ar", Name = "مدير نظام" },
            new UserTypeDetail { UserTypeId = 1, Locale = "en", Name = "Administrator" },
            new UserTypeDetail { UserTypeId = 2, Locale = "ar", Name = "مدير فرع" },
            new UserTypeDetail { UserTypeId = 2, Locale = "en", Name = "Branch_Manager" },
            new UserTypeDetail { UserTypeId = 3, Locale = "ar", Name = "مدير شفت" },
            new UserTypeDetail { UserTypeId = 3, Locale = "en", Name = "Shift_MAnager" },
            new UserTypeDetail { UserTypeId = 4, Locale = "ar", Name = "موظف" },
            new UserTypeDetail { UserTypeId = 4, Locale = "en", Name = "Employee" },
            new UserTypeDetail { UserTypeId = 5, Locale = "ar", Name = "مراقب جودة" },
            new UserTypeDetail { UserTypeId = 5, Locale = "en", Name = "Quality Controller" },
            new UserTypeDetail { UserTypeId = 6, Locale = "ar", Name = "مدير قسم" },
            new UserTypeDetail { UserTypeId = 6, Locale = "en", Name = "Department Manager" });
    }
}
