using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;

namespace ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

public sealed class InformationPageBrand : ISoftDelete, IModularEntityProvider, IMapTo<InformationPageBrandResponse>
{
    public int InformationPageId { get; set; }
    public InformationPage InformationPage { get; set; } = null!;
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile) =>
        profile.CreateMap<InformationPageBrand, InformationPageBrandResponse>();

    public void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InformationPageBrand>(entity =>
        {
            entity.ToTable("InformationPageBrands", ModulesSchemaConstants.Content);
            entity.HasKey(link => new { link.InformationPageId, link.BrandId });
            entity.HasIndex(link => new { link.BrandId, link.InformationPageId });
            entity.Property(row => row.IsDeleted).IsConcurrencyToken();
            entity.HasOne(link => link.Brand).WithMany()
                .HasForeignKey(link => link.BrandId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter("ActiveBrand", link => link.Brand.IsActive && !link.Brand.IsDeleted);
            entity.HasOne(link => link.InformationPage)
                .WithMany(page => page.InformationPageBrands)
                .HasForeignKey(link => link.InformationPageId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter("ActiveParent", link => !link.InformationPage.IsDeleted);
        });
    }
}
