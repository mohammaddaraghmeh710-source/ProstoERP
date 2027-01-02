using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Nationalities;

public sealed class Nationality : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<NationalityResponse>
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
    public ICollection<NationalityDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<Nationality, NationalityResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<Nationality, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<NationalityRequest, Nationality>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Nationality>();
        entity.ToTable("Nationalities", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 16);
        entity.HasMany(row => row.Details).WithOne(detail => detail.Nationality)
            .HasForeignKey(detail => detail.NationalityId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new Nationality
            {
                Id = 1,
                ObjectKey = new Guid("fdbbd9ee-6099-5999-bffd-9c15023631c0"),
                SortOrder = 1
            },
            new Nationality
            {
                Id = 2,
                ObjectKey = new Guid("4d6fe2fc-2e94-589b-8e40-13389434a3ff"),
                SortOrder = 2
            },
            new Nationality
            {
                Id = 3,
                ObjectKey = new Guid("d213dfa4-c311-5253-abe5-e89d256b2714"),
                SortOrder = 3
            },
            new Nationality
            {
                Id = 4,
                ObjectKey = new Guid("b3b7ac94-b627-52cf-9982-d238325b7953"),
                SortOrder = 4
            },
            new Nationality
            {
                Id = 5,
                ObjectKey = new Guid("160093b6-216a-5d76-a81a-c7c551d9c4e5"),
                SortOrder = 5
            },
            new Nationality
            {
                Id = 6,
                ObjectKey = new Guid("06b1a8f4-cd2f-5ded-88f1-26106135db9d"),
                SortOrder = 6
            },
            new Nationality
            {
                Id = 7,
                ObjectKey = new Guid("ba87f8a6-a3dd-59b3-85bf-339d8333132a"),
                SortOrder = 7
            },
            new Nationality
            {
                Id = 8,
                ObjectKey = new Guid("a8d59807-fc6b-5aa9-8ba8-9770217670ed"),
                SortOrder = 8
            },
            new Nationality
            {
                Id = 9,
                ObjectKey = new Guid("df6370eb-e159-58f3-a7b4-155b9f8bb957"),
                SortOrder = 9
            },
            new Nationality
            {
                Id = 10,
                ObjectKey = new Guid("4925f327-8d13-5dba-8bef-ea1eec54f081"),
                SortOrder = 10
            },
            new Nationality
            {
                Id = 11,
                ObjectKey = new Guid("51640c77-1484-518b-bff3-b9fd26e81de9"),
                SortOrder = 11
            },
            new Nationality
            {
                Id = 12,
                ObjectKey = new Guid("aaa85c26-fe3a-5575-a609-477ddf6e6a92"),
                SortOrder = 12
            },
            new Nationality
            {
                Id = 13,
                ObjectKey = new Guid("89ab4c35-ff7e-548e-81b2-4447944d2ccf"),
                SortOrder = 13
            });
    }
}
