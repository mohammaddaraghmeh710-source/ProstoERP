using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.UserStatuses;

public sealed class UserStatus : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<UserStatusResponse>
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
    public ICollection<UserStatusDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<UserStatus, UserStatusResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<UserStatus, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<UserStatusRequest, UserStatus>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserStatus>();
        entity.ToTable("UserStatuses", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 4);
        entity.HasMany(row => row.Details).WithOne(detail => detail.UserStatus)
            .HasForeignKey(detail => detail.UserStatusId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new UserStatus
            {
                Id = 1,
                ObjectKey = new Guid("7babc08b-019a-526c-8339-f1fb1456244b"),
                SortOrder = 1
            },
            new UserStatus
            {
                Id = 2,
                ObjectKey = new Guid("2cd5705f-b574-5e89-867e-998019be504b"),
                SortOrder = 2
            },
            new UserStatus
            {
                Id = 3,
                ObjectKey = new Guid("21cea3a6-3d1b-5a71-97ee-a00c3a742507"),
                SortOrder = 3
            });
    }
}
