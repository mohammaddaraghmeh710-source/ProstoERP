using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ProstoERP.Framework.Common.Middlewares;

/// <summary>
///     Middleware to add security headers and remove sensitive information from responses
/// </summary>
public class SecurityHeadersMiddleware
{
    private const string CspHeader = "Content-Security-Policy";
    private const string CspReportOnlyHeader = "Content-Security-Policy-Report-Only";

    /// <summary>
    ///     What the built page carries where the nonce belongs. Vite writes it into the page at build
    ///     time (<c>html.cspNonce</c>); it is replaced with the real nonce as the page is served.
    /// </summary>
    private const string PageNoncePlaceholder = "__CSP_NONCE__";

    private const string NonceItemKey = "ProstoERP.CspNonce";

    private readonly RequestDelegate _next;
    private readonly SecurityHeadersOptions _options;

    // The policy differs between HTTP and HTTPS by one directive (upgrade-insecure-requests), so
    // both variants are composed once at startup rather than per response.
    private readonly string _policyHttp;
    private readonly string _policyHttps;

    public SecurityHeadersMiddleware(RequestDelegate next, IOptions<SecurityHeadersOptions> options)
    {
        _next = next;
        _options = options.Value;

        if (!string.IsNullOrWhiteSpace(_options.ContentSecurityPolicy))
        {
            _policyHttp = _policyHttps = _options.ContentSecurityPolicy.Trim();
        }
        else
        {
            _policyHttp = _options.Csp.Build(false);
            _policyHttps = _options.Csp.Build(true);
        }
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // One nonce per response, decided before anything is written: the header and the page have
        // to carry the same value. See Phase 2 report V16.
        context.Items[NonceItemKey] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        // Remove sensitive headers that disclose server information
        context.Response.OnStarting(() =>
        {
            // Server header (IIS, Kestrel version info). Replaced, not just removed: see
            // SecurityHeadersOptions.ServerHeader. Phase 2 report V06.
            if (string.IsNullOrWhiteSpace(_options.ServerHeader))
                context.Response.Headers.Remove("Server");
            else
                context.Response.Headers["Server"] = _options.ServerHeader.Trim();

            // Remove X-Powered-By header (ASP.NET version info)
            if (context.Response.Headers.ContainsKey("X-Powered-By")) context.Response.Headers.Remove("X-Powered-By");

            // Remove X-AspNet-Version header
            if (context.Response.Headers.ContainsKey("X-AspNet-Version"))
                context.Response.Headers.Remove("X-AspNet-Version");

            // Remove X-AspNetMvc-Version header
            if (context.Response.Headers.ContainsKey("X-AspNetMvc-Version"))
                context.Response.Headers.Remove("X-AspNetMvc-Version");

            // Add security headers
            AddSecurityHeaders(context);

            return Task.CompletedTask;
        });

        if (!MayServePage(context))
        {
            await _next(context);
            return;
        }

        await ServeWithNonceAsync(context);
    }

    /// <summary>
    ///     A request that can come back as one of the portal's pages: a plain GET for something that
    ///     is neither the API nor a file. Only these are held back to have the nonce written in, so
    ///     API responses and downloads still stream straight through.
    /// </summary>
    private static bool MayServePage(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method))
            return false;

        var path = context.Request.Path;
        if (path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase))
            return false;

        // Everything but a known asset. A route can contain a dot, and a request for an asset that
        // does not exist falls back to the page, so "has an extension" is not the same as "is a file".
        return !AssetExtensions.Contains(Path.GetExtension(path.Value ?? string.Empty));
    }

    private static readonly HashSet<string> AssetExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".js", ".mjs", ".css", ".map", ".json", ".ico", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg",
        ".woff", ".woff2", ".ttf", ".eot", ".otf", ".pdf", ".mp4", ".webm", ".txt", ".xml", ".ts", ".tsx"
    };

    private async Task ServeWithNonceAsync(HttpContext context)
    {
        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        buffer.Position = 0;

        var isPage = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;
        var isEncoded = context.Response.Headers.ContainsKey("Content-Encoding");
        if (!isPage || isEncoded || buffer.Length == 0)
        {
            await buffer.CopyToAsync(original);
            return;
        }

        var page = Encoding.UTF8.GetString(buffer.ToArray())
            .Replace(PageNoncePlaceholder, (string)context.Items[NonceItemKey]!, StringComparison.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(page);

        if (context.Response.ContentLength is not null)
            context.Response.ContentLength = bytes.Length;

        await original.WriteAsync(bytes);
    }

    private void AddSecurityHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;

        // X-Content-Type-Options: Prevent MIME type sniffing
        if (!headers.ContainsKey("X-Content-Type-Options")) headers.Append("X-Content-Type-Options", "nosniff");

        // X-Frame-Options: Prevent clickjacking attacks
        // DENY: Completely blocks the page from being displayed in any frame/iframe
        if (!headers.ContainsKey("X-Frame-Options")) headers.Append("X-Frame-Options", "DENY");

        // X-XSS-Protection: Enable XSS filtering (legacy browsers)
        if (!headers.ContainsKey("X-XSS-Protection")) headers.Append("X-XSS-Protection", "1; mode=block");

        // Referrer-Policy: Control referrer information
        if (!headers.ContainsKey("Referrer-Policy"))
            headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions-Policy: Control browser features and APIs
        if (!headers.ContainsKey("Permissions-Policy"))
            headers.Append("Permissions-Policy",
                "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()");

        AddContentSecurityPolicy(context, headers);

        AddCacheDirectives(context, headers);

        // Strict-Transport-Security: Force HTTPS connections
        // max-age=31536000 = 1 year (recommended minimum)
        // includeSubDomains = Apply to all subdomains
        // preload = Allow inclusion in browser HSTS preload lists
        if (_options.EnableHsts && IsHttps(context) && !headers.ContainsKey("Strict-Transport-Security"))
            headers.Append("Strict-Transport-Security",
                $"max-age={_options.HstsMaxAgeSeconds}; includeSubDomains; preload");
    }

    /// <summary>
    ///     Whether the visitor reached the site over HTTPS, which is not always what the application
    ///     itself sees: behind a load balancer or WAF that ends TLS, the request arrives here as plain
    ///     HTTP and says how it started in <c>X-Forwarded-Proto</c>. Judging by the connection alone
    ///     left Strict-Transport-Security off every response. See Phase 2 report V14.
    ///
    ///     The header is taken at its word. All it can do here is add response headers that a browser
    ///     on a plain HTTP connection ignores, so a caller who forges it gains nothing.
    /// </summary>
    private bool IsHttps(HttpContext context)
    {
        if (context.Request.IsHttps || _options.AssumeHttps)
            return true;

        var forwardedProto = context.Request.Headers["X-Forwarded-Proto"].ToString();
        if (string.IsNullOrWhiteSpace(forwardedProto))
            return false;

        // A chain of proxies lists one value per hop; the first is the visitor's own connection.
        var original = forwardedProto.Split(',', 2)[0].Trim();
        return string.Equals(original, "https", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Cache-Control: no-store and Pragma: no-cache - Phase 2 report V13.
    ///
    ///     A response that says nothing about caching may be kept by the browser, and whoever uses the
    ///     same computer next can read it back. An endpoint that set its own Cache-Control keeps it,
    ///     except for a page: whatever serves the HTML tends to send "no-cache", which still lets the
    ///     browser store it.
    /// </summary>
    private void AddCacheDirectives(HttpContext context, IHeaderDictionary headers)
    {
        if (!_options.PreventCaching)
            return;

        var isPage = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;
        if (!isPage && headers.ContainsKey("Cache-Control"))
            return;

        if (IsSharedStaticAsset(context))
            return;

        headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        headers["Pragma"] = "no-cache";
        headers["Expires"] = "0";
    }

    /// <summary>
    ///     A script, style, image or font served from outside the API. Anything under <c>/api</c> or
    ///     <c>/hubs</c> is never one, whatever its type: an attachment or a signature image is a
    ///     user's own file even though it is an image.
    /// </summary>
    private static bool IsSharedStaticAsset(HttpContext context)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase))
            return false;

        var contentType = context.Response.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
            return false;

        return contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
               || contentType.StartsWith("font/", StringComparison.OrdinalIgnoreCase)
               || contentType.StartsWith("text/css", StringComparison.OrdinalIgnoreCase)
               || contentType.Contains("javascript", StringComparison.OrdinalIgnoreCase)
               || contentType.Contains("font-woff", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Content-Security-Policy - Security report case 12.
    ///
    ///     Each host contributes only the external origins it actually loads; the hardening baseline
    ///     ('self' as the default source, no object-src, no base-uri injection, no framing) lives in
    ///     <see cref="ContentSecurityPolicyOptions.Build" /> so it cannot be dropped by accident.
    ///
    ///     Report-only mode is deliberately not all-or-nothing: <c>frame-ancestors</c> is not
    ///     enforceable from a report-only header, and it is the CSP half of the anti-clickjacking
    ///     control (Security report case 10). So while the full policy is being validated in
    ///     report-only mode, an enforcing policy carrying just <c>frame-ancestors</c> ships alongside
    ///     it - a browser applies the strictest of every policy it is given.
    /// </summary>
    private void AddContentSecurityPolicy(HttpContext context, IHeaderDictionary headers)
    {
        var csp = _options.Csp;
        string[] frameAncestors = csp.FrameAncestors.Length > 0 ? csp.FrameAncestors : ["'none'"];
        var frameAncestorsPolicy = $"frame-ancestors {string.Join(' ', frameAncestors)}";

        if (!csp.Enabled)
        {
            if (!headers.ContainsKey(CspHeader)) headers.Append(CspHeader, frameAncestorsPolicy);
            return;
        }

        var policy = IsHttps(context) ? _policyHttps : _policyHttp;

        if (csp.ReportOnly)
        {
            if (!headers.ContainsKey(CspReportOnlyHeader)) headers.Append(CspReportOnlyHeader, WithNonce(policy, context));
            if (!headers.ContainsKey(CspHeader)) headers.Append(CspHeader, frameAncestorsPolicy);
            return;
        }

        if (!headers.ContainsKey(CspHeader)) headers.Append(CspHeader, WithNonce(policy, context));
    }

    private static string WithNonce(string policy, HttpContext context)
        => policy.Replace(
            ContentSecurityPolicyOptions.NoncePlaceholder,
            context.Items[NonceItemKey] as string ?? string.Empty,
            StringComparison.Ordinal);
}
