using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.UserStatuses;

public sealed class UserStatusDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<UserStatusDetailResponse>
{
    private string _locale = string.Empty;

    public int UserStatusId { get; set; }
    public UserStatus UserStatus { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<UserStatusDetail, UserStatusDetailResponse>();
        profile.CreateMap<UserStatusDetail, LookupDetailsResult>();
        profile.CreateMap<UserStatusDetailRequest, UserStatusDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserStatusDetail>();
        entity.ToTable("UserStatusDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.UserStatusId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.UserStatus.IsDeleted);
        entity.HasData(
            new UserStatusDetail { UserStatusId = 1, Locale = "ar", Name = "على رأس عمله" },
            new UserStatusDetail { UserStatusId = 1, Locale = "en", Name = "On Duty" },
            new UserStatusDetail { UserStatusId = 2, Locale = "ar", Name = "مجاز" },
            new UserStatusDetail { UserStatusId = 2, Locale = "en", Name = "On Leave" },
            new UserStatusDetail { UserStatusId = 3, Locale = "ar", Name = "غائب" },
            new UserStatusDetail { UserStatusId = 3, Locale = "en", Name = "Absent" });
    }
}
