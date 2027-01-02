using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;

namespace ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

public sealed class InformationPage : IBaseEntity<int>, ISoftDelete, IModularEntityProvider,
    IMapTo<InformationPageContentResponse>
{
    public int Id { get; set; }
    public Guid ObjectKey { get; set; } = Guid.NewGuid();
    public int ItemOrder { get; set; }
    public bool IsPublished { get; set; }
    public PublishModeEnum PublishModeId { get; set; } = PublishModeEnum.Immediate;
    public PublishMode PublishMode { get; set; } = null!;
    public DateTime? StartUtc { get; set; }
    public DateTime? EndUtc { get; set; }
    public int VersionNumber { get; set; } = 1;
    public int AccessRevision { get; set; }
    public AudienceEnum AudienceId { get; set; } = AudienceEnum.Employees;
    public Audience Audience { get; set; } = null!;
    public bool AllUserTypes { get; set; }
    public bool AllCustomers { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedOn { get; set; }
    public bool IsDeleted { get; set; }
    public int? DeletedBy { get; set; }
    public DateTime? DeletedUtc { get; set; }

    public ICollection<InformationPageDetail> InformationPageDetails { get; set; } = [];
    public ICollection<InformationPageBrand> InformationPageBrands { get; set; } = [];
    public ICollection<InformationPageRole> InformationPageRoles { get; set; } = [];

    public void Mapping(Profile profile) =>
        profile.CreateMap<InformationPage, InformationPageContentResponse>()
            .ForMember(dto => dto.PublishMode, opt => opt.MapFrom(page => page.PublishModeId.ToCode()))
            .ForMember(dto => dto.Audience, opt => opt.MapFrom(page => page.AudienceId.ToCode()));

    public void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InformationPage>(entity =>
        {
            entity.ToTable("InformationPages", ModulesSchemaConstants.Content, table =>
            {
                table.HasCheckConstraint("CK_InformationPages_Order", "[ItemOrder] >= 0");
                table.HasCheckConstraint("CK_InformationPages_Schedule",
                    $"([PublishModeId] = {PublishModeEnum.Immediate.ToId()} AND [StartUtc] IS NULL AND [EndUtc] IS NULL) OR " +
                    $"([PublishModeId] = {PublishModeEnum.Scheduled.ToId()} AND [StartUtc] IS NOT NULL AND [EndUtc] IS NOT NULL " +
                    "AND [EndUtc] > [StartUtc])");
            });
            entity.HasKey(page => page.Id);
            entity.Property(page => page.Id).UseIdentityColumn();
            entity.HasIndex(page => page.ObjectKey).IsUnique();
            entity.HasIndex(page => new { page.IsDeleted, page.IsPublished, page.ItemOrder, page.Id });

            entity.Property(page => page.PublishModeId)
                .HasConversion(value => value.ToId(), id => id.ToPublishModeEnum());
            entity.HasOne(page => page.PublishMode).WithMany()
                .HasForeignKey(page => page.PublishModeId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(page => page.AudienceId)
                .HasConversion(value => value.ToId(), id => id.ToAudienceEnum());
            entity.HasOne(page => page.Audience).WithMany()
                .HasForeignKey(page => page.AudienceId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(page => page.VersionNumber).IsConcurrencyToken();
            entity.Property(page => page.AccessRevision).IsConcurrencyToken();
            entity.Property(page => page.IsDeleted).IsConcurrencyToken();

            // SQL datetime2 does not retain DateTime.Kind. Restore UTC on materialization.
            var utc = new ValueConverter<DateTime, DateTime>(
                value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            entity.Property(page => page.StartUtc).HasConversion(utc).HasPrecision(0);
            entity.Property(page => page.EndUtc).HasConversion(utc).HasPrecision(0);
            entity.Property(page => page.DeletedUtc).HasConversion(utc).HasPrecision(0);

            // The common audit interface uses strings. Preserve the ERP's integer actor IDs in SQL.
            entity.Property(page => page.CreatedBy).HasConversion<int>().IsRequired();
            entity.Property(page => page.UpdatedBy).HasConversion<int>();
            var auditUtc = new ValueConverter<DateTimeOffset, DateTime>(
                value => value.UtcDateTime, value => new DateTimeOffset(value, TimeSpan.Zero));
            entity.Property(page => page.CreatedOn).HasConversion(auditUtc).HasPrecision(0).IsRequired();
            entity.Property(page => page.UpdatedOn).HasConversion(auditUtc).HasPrecision(0);
        });
    }
}
