using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.OperatorFilters;

public sealed class OperatorFilterLookup : IBaseEntity<OperatorFilter>, ISoftDelete, IModularEntityProvider,
    IMapTo<OperatorFilterLookupResponse>
{
    public OperatorFilter Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<OperatorFilterLookupDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<OperatorFilterLookup, OperatorFilterLookupResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<OperatorFilterLookup, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Id, opt => opt.MapFrom(row => row.Id.ToId()));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OperatorFilterLookup>();
        entity.ToTable("OperatorFilters", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.Id).HasConversion(value => value.ToId(), id => id.ToOperatorFilter());
        entity.Property(row => row.Code).HasMaxLength(100).IsRequired();
        entity.HasIndex(row => row.Code).IsUnique();
        entity.HasMany(row => row.Details).WithOne(detail => detail.OperatorFilterLookup)
            .HasForeignKey(detail => detail.OperatorFilterLookupId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(Enum.GetValues<OperatorFilter>().Select(Seed));
    }

    private static OperatorFilterLookup Seed(OperatorFilter value) => new()
    {
        Id = value,
        ObjectKey = value.ToGuid(),
        Code = value.ToString(),
    };
}
