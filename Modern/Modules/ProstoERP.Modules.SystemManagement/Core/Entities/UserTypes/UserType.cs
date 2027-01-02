using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;

public sealed class UserType : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<UserTypeResponse>, IPublishedLookup
{
    public int Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public int SortOrder { get; set; }
    public long Revision { get; set; }
    public Guid EventId { get; set; }
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<UserTypeDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<UserType, UserTypeResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<UserType, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<UserType, UserTypeEvent>();
        profile.CreateMap<UserTypeRequest, UserType>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserType>();
        entity.ToTable("UserTypes", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 9);
        LookupChanges.Configure(entity);
        entity.HasMany(row => row.Details).WithOne(detail => detail.UserType)
            .HasForeignKey(detail => detail.UserTypeId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new UserType
            {
                Id = 1,
                ObjectKey = new Guid("fda9716d-291e-52fc-ab25-1e941b1df70e"),
                SortOrder = 1,
                Revision = 1,
                EventId = new Guid("78231436-457c-5b51-9990-4a7933989bc9")
            },
            new UserType
            {
                Id = 2,
                ObjectKey = new Guid("c19dfa86-f371-5d01-b05b-3d9542c176b3"),
                SortOrder = 2,
                Revision = 1,
                EventId = new Guid("0dc60d83-3b1e-570e-afdb-750ca0376e71")
            },
            new UserType
            {
                Id = 3,
                ObjectKey = new Guid("38ca2a31-7d7c-5706-86e9-c19b83137adb"),
                SortOrder = 4,
                Revision = 1,
                EventId = new Guid("aefc4389-9fd2-53ba-a8ef-7daa80791eb8")
            },
            new UserType
            {
                Id = 4,
                ObjectKey = new Guid("4bb24e2e-5a19-50e2-b22e-17cf79394750"),
                SortOrder = 5,
                Revision = 1,
                EventId = new Guid("a8932acf-86ba-56c2-a1ba-2a3e37846e39")
            },
            new UserType
            {
                Id = 5,
                ObjectKey = new Guid("09701f4f-56a2-5dbe-9aa3-933e60d226b6"),
                SortOrder = 6,
                Revision = 1,
                EventId = new Guid("2c06a30e-c55e-5b11-a46e-0f155436b466")
            },
            new UserType
            {
                Id = 6,
                ObjectKey = new Guid("c9730239-6e24-5c10-87e1-92e2a782624d"),
                SortOrder = 3,
                Revision = 1,
                EventId = new Guid("9bcd5746-deba-5872-9702-dc2c7588a15d")
            });
    }
}
