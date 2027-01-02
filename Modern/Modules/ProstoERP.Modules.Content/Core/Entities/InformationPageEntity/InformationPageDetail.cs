using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

public sealed class InformationPageDetail : ILocalization, ISoftDelete, IModularEntityProvider,
    IMapTo<InformationPageDetailResponse>
{
    private string _locale = string.Empty;

    public int InformationPageId { get; set; }
    public InformationPage InformationPage { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Title { get; set; } = null!;
    public string Summary { get; set; } = null!;
    public string Details { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile) =>
        profile.CreateMap<InformationPageDetail, InformationPageDetailResponse>();

    public void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InformationPageDetail>(entity =>
        {
            entity.ToTable("InformationPageDetails", ModulesSchemaConstants.Content);
            entity.HasKey(detail => new { detail.InformationPageId, detail.Locale });
            entity.Property(detail => detail.Locale).IsRequired().HasMaxLength(10)
                .UsePropertyAccessMode(PropertyAccessMode.Property);
            entity.Property(detail => detail.Title).IsRequired().HasMaxLength(250);
            entity.Property(detail => detail.Summary).IsRequired().HasMaxLength(2000);
            entity.Property(detail => detail.Details).IsRequired().HasColumnType("nvarchar(max)");

            entity.Property(row => row.IsDeleted).IsConcurrencyToken();
            entity.HasOne(detail => detail.InformationPage)
                .WithMany(page => page.InformationPageDetails)
                .HasForeignKey(detail => detail.InformationPageId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter("ActiveParent", detail => !detail.InformationPage.IsDeleted);
        });
    }
}
