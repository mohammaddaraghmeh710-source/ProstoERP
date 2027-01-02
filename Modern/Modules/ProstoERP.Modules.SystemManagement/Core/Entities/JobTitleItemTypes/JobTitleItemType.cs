using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.JobTitleItemTypes;

public sealed class JobTitleItemType : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<JobTitleItemTypeResponse>
{
    public int Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public int SortOrder { get; set; }
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<JobTitleItemTypeDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<JobTitleItemType, JobTitleItemTypeResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<JobTitleItemType, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<JobTitleItemTypeRequest, JobTitleItemType>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<JobTitleItemType>();
        entity.ToTable("JobTitleItemTypes", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 9);
        entity.HasMany(row => row.Details).WithOne(detail => detail.JobTitleItemType)
            .HasForeignKey(detail => detail.JobTitleItemTypeId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new JobTitleItemType
            {
                Id = 4,
                ObjectKey = new Guid("69522daa-28eb-5f03-a3ec-541cd64bd887"),
                SortOrder = 1
            },
            new JobTitleItemType
            {
                Id = 5,
                ObjectKey = new Guid("371ee144-03fd-554b-997c-75cae6f7ca02"),
                SortOrder = 1
            },
            new JobTitleItemType
            {
                Id = 6,
                ObjectKey = new Guid("d58ef555-ee22-58c8-8a50-4245b28a98a8"),
                SortOrder = 1
            },
            new JobTitleItemType
            {
                Id = 7,
                ObjectKey = new Guid("2fa123cc-4875-5e52-a9f5-c27a34849cb7"),
                SortOrder = 1
            });
    }
}
