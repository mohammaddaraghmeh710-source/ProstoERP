using AutoMapper;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Framework.Data.Core.Entities;

public static class LookupMapping
{
    // Merge by locale into tracked rows to preserve parent keys and revive existing translations.
    public static void Merge<TSource, TDetail>(IEnumerable<TSource> source, ICollection<TDetail> target,
        Func<TSource, string> locale, ResolutionContext context) where TDetail : class, IDetails, ISoftDelete
    {
        var existing = target.ToDictionary(detail => detail.Locale);
        foreach (var item in source)
        {
            var key = locale(item).Trim().ToLowerInvariant();
            if (existing.Remove(key, out var row))
            {
                row.IsDeleted = false;
                context.Mapper.Map(item, row);
            }
            else target.Add(context.Mapper.Map<TDetail>(item));
        }

        foreach (var retired in existing.Values)
            retired.IsDeleted = true;
    }

    public static string Name<TDetail>(IEnumerable<TDetail> details) where TDetail : class, IDetails, ISoftDelete
    {
        var locale = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "ar";
        return details.FirstOrDefault(detail => detail.Locale == locale && !detail.IsDeleted)?.Name ?? string.Empty;
    }
}
