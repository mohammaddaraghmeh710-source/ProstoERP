using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Constants;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.Common.Contracts.Results.Lookups;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Core.Entities.OperatorFilters;

public sealed class OperatorFilterLookupDetail : ILocalization, ISoftDelete, IDetails, IModularEntityProvider,
    IMapTo<OperatorFilterLookupDetailResponse>
{
    private string _locale = string.Empty;

    public OperatorFilter OperatorFilterLookupId { get; set; }
    public OperatorFilterLookup OperatorFilterLookup { get; set; } = null!;
    public string Locale
    {
        get => _locale;
        set => _locale = value.Trim().ToLowerInvariant();
    }

    public string Name { get; set; } = null!;
    public bool IsDeleted { get; set; }

    public void Mapping(Profile profile)
    {
        profile.CreateMap<OperatorFilterLookupDetail, OperatorFilterLookupDetailResponse>();
        profile.CreateMap<OperatorFilterLookupDetail, LookupDetailsResult>();
    }

    public void Configure(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OperatorFilterLookupDetail>();
        entity.ToTable("OperatorFilterLookupDetails", ModulesSchemaConstants.SystemManagement);
        entity.HasKey(detail => new { detail.OperatorFilterLookupId, detail.Locale });
        entity.Property(detail => detail.Locale).HasMaxLength(10)
            .UsePropertyAccessMode(PropertyAccessMode.Property);
        entity.Property(detail => detail.Name).IsRequired().HasMaxLength(250);
        entity.Property(detail => detail.IsDeleted).IsConcurrencyToken();
        entity.HasQueryFilter("ActiveParent", detail => !detail.OperatorFilterLookup.IsDeleted);
        entity.HasData(
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Equal, Locale = "ar", Name = "يساوي" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Equal, Locale = "en", Name = "Equal" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Contains, Locale = "ar", Name = "يحتوي على" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Contains, Locale = "en", Name = "Contains" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.GreaterThan, Locale = "ar", Name = "أكبر من" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.GreaterThan, Locale = "en", Name = "Greater Than" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.LessThan, Locale = "ar", Name = "أقل من" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.LessThan, Locale = "en", Name = "Less Than" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.NotEqual, Locale = "ar", Name = "لا يساوي" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.NotEqual, Locale = "en", Name = "Not Equal" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Custom, Locale = "ar", Name = "مخصص" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.Custom, Locale = "en", Name = "Custom" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.In, Locale = "ar", Name = "ضمن" },
            new OperatorFilterLookupDetail { OperatorFilterLookupId = OperatorFilter.In, Locale = "en", Name = "In" });
    }
}
