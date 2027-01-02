using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.SystemGuideLevels;

public sealed class SystemGuideLevel : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<SystemGuideLevelResponse>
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
    public ICollection<SystemGuideLevelDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<SystemGuideLevel, SystemGuideLevelResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<SystemGuideLevel, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<SystemGuideLevelRequest, SystemGuideLevel>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SystemGuideLevel>();
        entity.ToTable("SystemGuideLevels", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 60);
        entity.HasMany(row => row.Details).WithOne(detail => detail.SystemGuideLevel)
            .HasForeignKey(detail => detail.SystemGuideLevelId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new SystemGuideLevel
            {
                Id = 3,
                ObjectKey = new Guid("41dcb59a-5326-5d6b-8958-96e64b05f904"),
                SortOrder = 1
            },
            new SystemGuideLevel
            {
                Id = 4,
                ObjectKey = new Guid("1fe320a8-5f20-5370-85e6-f3b949d68337"),
                SortOrder = 2
            },
            new SystemGuideLevel
            {
                Id = 5,
                ObjectKey = new Guid("03bc03e8-dfbb-5bf3-9111-07e73313b171"),
                SortOrder = 3
            },
            new SystemGuideLevel
            {
                Id = 6,
                ObjectKey = new Guid("10e39c0e-f98f-57e2-af68-e5814df592df"),
                SortOrder = 4
            },
            new SystemGuideLevel
            {
                Id = 7,
                ObjectKey = new Guid("c5f7c6f8-8b8c-56eb-8b7d-b862154b4aad"),
                SortOrder = 5
            },
            new SystemGuideLevel
            {
                Id = 58,
                ObjectKey = new Guid("6de59eae-b573-5829-9901-b41a9230d721"),
                SortOrder = 6
            },
            new SystemGuideLevel
            {
                Id = 59,
                ObjectKey = new Guid("55a17912-8ce2-5200-9736-e046c1bf4607"),
                SortOrder = 7
            });
    }
}
