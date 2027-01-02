using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Shifts;

public sealed class Shift : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<ShiftResponse>
{
    public int Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly RamadanStartTime { get; set; }
    public TimeOnly RamadanEndTime { get; set; }
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<ShiftDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<Shift, ShiftResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<Shift, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<ShiftRequest, Shift>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Shift>();
        entity.ToTable("Shifts", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 6);
        entity.Property(row => row.StartTime).HasPrecision(0);
        entity.Property(row => row.EndTime).HasPrecision(0);
        entity.Property(row => row.RamadanStartTime).HasPrecision(0);
        entity.Property(row => row.RamadanEndTime).HasPrecision(0);
        entity.HasMany(row => row.Details).WithOne(detail => detail.Shift)
            .HasForeignKey(detail => detail.ShiftId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new Shift
            {
                Id = 1,
                ObjectKey = new Guid("9fb9e356-e7e9-5012-8301-6d890a02f767"),
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(16, 0),
                RamadanStartTime = new TimeOnly(8, 0),
                RamadanEndTime = new TimeOnly(16, 0)
            },
            new Shift
            {
                Id = 2,
                ObjectKey = new Guid("a6f52332-8bb4-53d2-8e4f-c3309dacd8e6"),
                StartTime = new TimeOnly(16, 0),
                EndTime = new TimeOnly(0, 0),
                RamadanStartTime = new TimeOnly(16, 0),
                RamadanEndTime = new TimeOnly(0, 0)
            },
            new Shift
            {
                Id = 3,
                ObjectKey = new Guid("87ded097-eeca-52f4-ad15-f512c22c7bfc"),
                StartTime = new TimeOnly(0, 0),
                EndTime = new TimeOnly(8, 0),
                RamadanStartTime = new TimeOnly(0, 0),
                RamadanEndTime = new TimeOnly(8, 0)
            });
    }
}
