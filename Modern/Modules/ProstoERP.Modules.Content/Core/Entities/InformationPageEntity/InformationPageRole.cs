using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;

namespace ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

public sealed class InformationPageRole : ISoftDelete, IModularEntityProvider, IMapTo<InformationPageRoleResponse>
{
    public int InformationPageId { get; set; }
    public InformationPage InformationPage { get; set; } = null!;
    public int UserTypeId { get; set; }
    public UserType UserType { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile) =>
        profile.CreateMap<InformationPageRole, InformationPageRoleResponse>();

    public void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InformationPageRole>(entity =>
        {
            entity.ToTable("InformationPageRoles", ModulesSchemaConstants.Content);
            entity.HasKey(link => new { link.InformationPageId, link.UserTypeId });
            entity.HasIndex(link => new { link.UserTypeId, link.InformationPageId });
            entity.Property(row => row.IsDeleted).IsConcurrencyToken();
            entity.HasOne(link => link.UserType).WithMany()
                .HasForeignKey(link => link.UserTypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter("ActiveUserType", link => link.UserType.IsActive && !link.UserType.IsDeleted);
            entity.HasOne(link => link.InformationPage)
                .WithMany(page => page.InformationPageRoles)
                .HasForeignKey(link => link.InformationPageId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter("ActiveParent", link => !link.InformationPage.IsDeleted);
        });
    }
}
