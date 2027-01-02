using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.JobTitleItemTypes;

public sealed class JobTitleItemTypeDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<JobTitleItemTypeDetailResponse>
{
    private string _locale = string.Empty;

    public int JobTitleItemTypeId { get; set; }
    public JobTitleItemType JobTitleItemType { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<JobTitleItemTypeDetail, JobTitleItemTypeDetailResponse>();
        profile.CreateMap<JobTitleItemTypeDetail, LookupDetailsResult>();
        profile.CreateMap<JobTitleItemTypeDetailRequest, JobTitleItemTypeDetail>(MemberList.None)
            .ForMember(row => row.Name, opt => opt.MapFrom(dto => dto.Name.Trim()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<JobTitleItemTypeDetail>();
        entity.ToTable("JobTitleItemTypeDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.JobTitleItemTypeId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.JobTitleItemType.IsDeleted);
        entity.HasData(
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 4, Locale = "ar", Name = "طاولات" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 4, Locale = "en", Name = "طاولات" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 5, Locale = "ar", Name = "كراسي" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 5, Locale = "en", Name = "كراسي" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 6, Locale = "ar", Name = "ثلاجات" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 6, Locale = "en", Name = "ثلاجات" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 7, Locale = "ar", Name = "غازات" },
            new JobTitleItemTypeDetail { JobTitleItemTypeId = 7, Locale = "en", Name = "غازات" });
    }
}
