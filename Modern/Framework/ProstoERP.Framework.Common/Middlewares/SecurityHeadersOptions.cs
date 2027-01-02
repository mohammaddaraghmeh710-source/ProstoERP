namespace ProstoERP.Framework.Common.Middlewares;

/// <summary>
///     Configuration for <see cref="SecurityHeadersMiddleware" />, bound from the "SecurityHeaders"
///     section. Everything here has a safe default, so an absent section still emits the headers.
/// </summary>
public class SecurityHeadersOptions
{
    /// <summary>
    ///     Verbatim Content-Security-Policy, bypassing <see cref="Csp" /> entirely.
    ///
    ///     Only for an emergency override in a deployed environment - a policy pasted here loses the
    ///     hardening directives the builder guarantees (<c>object-src 'none'</c>, <c>base-uri</c>,
    ///     <c>frame-ancestors</c>). Prefer adding origins to <see cref="Csp" />.
    /// </summary>
    public string? ContentSecurityPolicy { get; set; }

    /// <summary>
    ///     The composed Content-Security-Policy. See Security report case 12.
    /// </summary>
    public ContentSecurityPolicyOptions Csp { get; set; } = new();

    /// <summary>
    ///     Emit Strict-Transport-Security on HTTPS responses. Off-switch exists because HSTS is
    ///     sticky in the browser: a wrong max-age on a host that must serve HTTP is hard to undo.
    /// </summary>
    public bool EnableHsts { get; set; } = true;

    public int HstsMaxAgeSeconds { get; set; } = 31536000;

    /// <summary>
    ///     Treat every request as having arrived over HTTPS. For a site whose TLS ends at a load
    ///     balancer or WAF that forwards plain HTTP and does not send <c>X-Forwarded-Proto</c>: the
    ///     application then sees HTTP on every request and would never emit
    ///     Strict-Transport-Security. See Phase 2 report V14.
    ///
    ///     Leave it off where the site really can be reached over plain HTTP. A browser ignores the
    ///     header there, so it would protect nobody while reading as if it did.
    /// </summary>
    public bool AssumeHttps { get; set; }

    /// <summary>
    ///     Tell the browser not to keep a copy of anything that may carry a user's data: every API
    ///     response, every download and the pages themselves. See Phase 2 report V13.
    ///
    ///     Scripts, styles, images and fonts served outside <c>/api</c> are left cacheable. They are
    ///     the same for every visitor and hold nothing personal, and refetching them on each page
    ///     load would slow the portal down for no gain.
    /// </summary>
    public bool PreventCaching { get; set; } = true;

    /// <summary>
    ///     What the <c>Server</c> response header is set to, so the real one - <c>Microsoft-IIS/10.0</c>
    ///     under IIS - is not sent. See Phase 2 report V06.
    ///
    ///     It is replaced rather than removed because removing it does nothing under IIS: the header
    ///     is not among the application's own when the response starts, IIS adds it afterwards, and
    ///     it only leaves it alone when the application has already supplied one. Keep the value free
    ///     of any product name or version. Empty removes the header instead, which is enough on a host
    ///     that does not add one of its own.
    /// </summary>
    public string ServerHeader { get; set; } = "ProstoERP";
}
