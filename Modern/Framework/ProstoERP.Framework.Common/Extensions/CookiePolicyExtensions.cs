using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Http;

namespace ProstoERP.Framework.Common.Extensions;

public static class CookiePolicyExtensions
{
    /// <summary>
    ///     Gives every cookie the portal writes the same floor: <c>HttpOnly</c>, <c>Secure</c> and a
    ///     <c>SameSite</c> of at least <c>Lax</c> (Phase 2 report V10, V11 and V12).
    ///
    ///     The cookies the portals set by hand already carried all three. The ones that did not were
    ///     the ones nobody wrote options for: clearing a cookie with <c>Cookies.Delete(name)</c>
    ///     sends a <c>Set-Cookie</c> with none of them, and so does anything the framework writes on
    ///     its own. This covers both without each call site having to remember.
    ///
    ///     It is a minimum, not an override: a cookie set to <c>Strict</c> stays <c>Strict</c>.
    ///     Must be registered before any middleware that writes a cookie.
    /// </summary>
    public static IApplicationBuilder UsePortalCookiePolicy(this IApplicationBuilder app)
        => app.UseCookiePolicy(new CookiePolicyOptions
        {
            MinimumSameSitePolicy = SameSiteMode.Lax,
            HttpOnly = HttpOnlyPolicy.Always,
            Secure = CookieSecurePolicy.Always
        });
}
