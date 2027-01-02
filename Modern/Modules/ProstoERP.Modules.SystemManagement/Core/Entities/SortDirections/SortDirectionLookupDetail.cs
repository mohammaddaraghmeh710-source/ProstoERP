using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SortDirections;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.SortDirections;

public sealed class SortDirectionLookupDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<SortDirectionLookupDetailResponse>
{
    private string _locale = string.Empty;

    public SortDirection SortDirectionLookupId { get; set; }
    public SortDirectionLookup SortDirectionLookup { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<SortDirectionLookupDetail, SortDirectionLookupDetailResponse>();
        profile.CreateMap<SortDirectionLookupDetail, LookupDetailsResult>();
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SortDirectionLookupDetail>();
        entity.ToTable("SortDirectionLookupDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.SortDirectionLookupId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.SortDirectionLookup.IsDeleted);
        entity.HasData(
            new SortDirectionLookupDetail { SortDirectionLookupId = SortDirection.Asc, Locale = "ar", Name = "تصاعدي" },
            new SortDirectionLookupDetail { SortDirectionLookupId = SortDirection.Asc, Locale = "en", Name = "Asc" },
            new SortDirectionLookupDetail { SortDirectionLookupId = SortDirection.Desc, Locale = "ar", Name = "تنازلي" },
            new SortDirectionLookupDetail { SortDirectionLookupId = SortDirection.Desc, Locale = "en", Name = "Desc" });
    }
}
