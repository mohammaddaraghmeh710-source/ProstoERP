using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;

public sealed class UserTypeDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<UserTypeDetailResponse>
{
    private string _locale = string.Empty;

    public int UserTypeId { get; set; }
    public UserType UserType { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<UserTypeDetail, UserTypeDetailResponse>();
        profile.CreateMap<UserTypeDetail, LookupDetailsResult>();
        profile.CreateMap<UserTypeDetailEvent, UserTypeDetail>(MemberList.None);
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserTypeDetail>();
        entity.ToTable("UserTypeDetails", ModulesSchemaConstants.Content);
        entity.HasKey(detail => new { detail.UserTypeId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.UserType.IsDeleted);
    }
}
