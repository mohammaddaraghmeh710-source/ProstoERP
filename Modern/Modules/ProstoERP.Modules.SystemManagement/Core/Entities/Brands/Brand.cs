using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Brands;

public sealed class Brand : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<BrandResponse>, IPublishedLookup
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
        profile.CreateMap<Brand, BrandEvent>();
        profile.CreateMap<BrandRequest, Brand>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Brand>();
        entity.ToTable("Brands", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 118);
        LookupChanges.Configure(entity);
        entity.HasMany(row => row.Details).WithOne(detail => detail.Brand)
            .HasForeignKey(detail => detail.BrandId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new Brand
            {
                Id = 29,
                ObjectKey = new Guid("20b21d8c-3ac2-5f1c-86b1-da5519933dcc"),
                Revision = 1,
                EventId = new Guid("45dcea64-cf78-59ec-bee2-c8c24ef8c3ae")
            },
            new Brand
            {
                Id = 113,
                ObjectKey = new Guid("10d59a35-e308-587e-9741-15babbbb0d1e"),
                Revision = 1,
                EventId = new Guid("650448c0-322c-58d9-bba4-6d73655d2b75")
            });
    }
}
