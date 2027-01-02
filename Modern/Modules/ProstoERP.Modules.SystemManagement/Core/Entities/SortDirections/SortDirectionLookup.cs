using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SortDirections;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.SortDirections;

public sealed class SortDirectionLookup : IBaseEntity<SortDirection>, ISoftDelete, IModularEntityProvider,
    IMapTo<SortDirectionLookupResponse>
{
    public SortDirection Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<SortDirectionLookupDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<SortDirectionLookup, SortDirectionLookupResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<SortDirectionLookup, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Id, opt => opt.MapFrom(row => row.Id.ToId()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SortDirectionLookup>();
        entity.ToTable("SortDirections", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.Id).HasConversion(value => value.ToId(), id => id.ToSortDirection());
        entity.Property(row => row.Code).HasMaxLength(100).IsRequired();
        entity.HasIndex(row => row.Code).IsUnique();
        entity.HasMany(row => row.Details).WithOne(detail => detail.SortDirectionLookup)
            .HasForeignKey(detail => detail.SortDirectionLookupId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(Enum.GetValues<SortDirection>().Select(Seed));
    }

    private static SortDirectionLookup Seed(SortDirection value) => new()
    {
        Id = value,
        ObjectKey = value.ToGuid(),
        Code = value.ToString(),
    };
}
