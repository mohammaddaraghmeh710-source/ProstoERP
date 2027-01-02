using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.PublishModes;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Entities;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.PublishModes;

public sealed class PublishMode : IBaseEntity<PublishModeEnum>, ISoftDelete, IModularEntityProvider,
    IMapTo<PublishModeResponse>, IPublishedLookup
{
    public PublishModeEnum Id { get; set; }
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
    public ICollection<PublishModeDetail> Details { get; set; } = [];

    public void Mapping(Profile profile)
    {
        profile.CreateMap<PublishMode, PublishModeResponse>()
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)));
        profile.CreateMap<PublishMode, LookupItemResult>()
            .ForMember(dto => dto.ParentId, opt => opt.Ignore())
            .ForMember(dto => dto.Details, opt => opt.MapFrom(row => row.Details.Where(detail => !detail.IsDeleted)))
            .ForMember(dto => dto.Name, opt => opt.MapFrom(row => LookupMapping.Name(row.Details)))
            .ForMember(dto => dto.Id, opt => opt.MapFrom(row => row.Id.ToId()));
        profile.CreateMap<PublishMode, PublishModeEvent>();
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PublishMode>();
        entity.ToTable("PublishModes", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => row.ObjectKey).IsUnique();
        entity.Property(row => row.IsDeleted).IsConcurrencyToken();
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.Id).HasConversion(value => value.ToId(), id => id.ToPublishModeEnum());
        entity.Property(row => row.Code).HasMaxLength(100).IsRequired();
        entity.HasIndex(row => row.Code).IsUnique();
        LookupChanges.Configure(entity);
        entity.HasMany(row => row.Details).WithOne(detail => detail.PublishMode)
            .HasForeignKey(detail => detail.PublishModeId).OnDelete(DeleteBehavior.Restrict);
        entity.HasData(Enum.GetValues<PublishModeEnum>().Select(Seed));
    }

    private static PublishMode Seed(PublishModeEnum value) => new()
    {
        Id = value,
        ObjectKey = value.ToGuid(),
        Code = value.ToCode(),
        Revision = 1,
        EventId = value switch
        {
            PublishModeEnum.Immediate => new Guid("1f046c4a-9f98-5f8b-bd0d-e311e748ca6b"),
            PublishModeEnum.Scheduled => new Guid("3422f1c7-3e4b-5276-85d7-61af6c0dfc43"),
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        }
    };
}
