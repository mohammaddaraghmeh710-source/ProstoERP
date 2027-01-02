using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Genders;

public sealed class Gender : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<GenderResponse>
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
    public ICollection<GenderDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<Gender, GenderResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<Gender, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Code, opt => opt.Ignore());
        profile.CreateMap<GenderRequest, Gender>(MemberList.None)
            .ForMember(row => row.Details, opt => opt.Ignore())
            .AfterMap((source, row, context) =>
                LookupMapping.Merge(source.Details, row.Details, detail => detail.Locale, context));
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Gender>();
        entity.ToTable("Genders", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).UseIdentityColumn(seed: 5);
        entity.HasMany(row => row.Details).WithOne(detail => detail.Gender)
            .HasForeignKey(detail => detail.GenderId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(
            new Gender
            {
                Id = 1,
                ObjectKey = new Guid("649ce5ac-cc98-5da9-b68b-78b449f6562f"),
                SortOrder = 1
            },
            new Gender
            {
                Id = 2,
                ObjectKey = new Guid("7514979d-3ee1-52f2-a21b-cdfa26f21565"),
                SortOrder = 2
            });
    }
}
