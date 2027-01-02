using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Audiences;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.Audiences;

public sealed class Audience : IBaseEntity<AudienceEnum>, ISoftDelete, IModularEntityProvider,
    IMapTo<AudienceResponse>, IPublishedLookup
{
    public AudienceEnum Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public long Revision { get; set; }
    public Guid EventId { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public ICollection<AudienceDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<Audience, AudienceResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<Audience, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Id, opt => opt.MapFrom(row => row.Id.ToId()));
        profile.CreateMap<Audience, AudienceEvent>();
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Audience>();
        entity.ToTable("Audiences", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.Id).HasConversion(value => value.ToId(), id => id.ToAudienceEnum());
        entity.Property(row => row.Code).HasMaxLength(100).IsRequired();
        entity.HasIndex(row => row.Code).IsUnique();
        LookupChanges.Configure(entity);
        entity.HasMany(row => row.Details).WithOne(detail => detail.Audience)
            .HasForeignKey(detail => detail.AudienceId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(Enum.GetValues<AudienceEnum>().Select(Seed));
    }

    private static Audience Seed(AudienceEnum value) => new()
    {
        Id = value,
        ObjectKey = value.ToGuid(),
        Code = value.ToCode(),
        Revision = 1,
        EventId = value switch
        {
            AudienceEnum.Employees => new Guid("0f2ff22c-33a0-5257-ad4a-332aa8f60a9d"),
            AudienceEnum.Customers => new Guid("cb45b8e9-2bca-5e38-952a-0ca5db2c1e30"),
            AudienceEnum.All => new Guid("e07c3f7f-6d4b-521b-94fb-e876ff2fecbd"),
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        }
    };
}
