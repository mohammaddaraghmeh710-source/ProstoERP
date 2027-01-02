using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.Content.Persistence;

namespace ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;

public sealed class Brand : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<BrandResponse>, ILookupProjection
{
    public int Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public long Revision { get; set; }
    public Guid EventId { get; set; }
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<BrandDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<Brand, BrandResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<Brand, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<BrandEvent, Brand>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Brand>();
        entity.ToTable("Brands", ModulesSchemaConstants.Content);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.Revision).IsConcurrencyToken();
        entity.HasMany(row => row.Details).WithOne(detail => detail.Brand)
            .HasForeignKey(detail => detail.BrandId).OnDelete(DeleteBehavior.Restrict);
    }
}
