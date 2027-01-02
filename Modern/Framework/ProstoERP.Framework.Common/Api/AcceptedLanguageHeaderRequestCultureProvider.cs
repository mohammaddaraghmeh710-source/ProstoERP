using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace ProstoERP.Framework.Common.Api;

public sealed class AcceptedLanguageHeaderRequestCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext context)
    {
        var language = context.Request.GetTypedHeaders().AcceptLanguage?
            .Where(entry => entry.Quality is null or > 0)
            .OrderByDescending(entry => entry.Quality ?? 1)
            .Select(entry => entry.Value.ToString().Split('-', 2)[0].ToLowerInvariant())
            .FirstOrDefault(code => code is "ar" or "en");

        return Task.FromResult(language is null ? null : new ProviderCultureResult(language));
    }
}
