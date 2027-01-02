using System.Text;

namespace ProstoERP.Framework.Common.Middlewares;

/// <summary>
///     Content-Security-Policy configuration, bound from "SecurityHeaders:Csp". See Security report
///     case 12.
///
///     The policy is composed rather than written out by hand: the middleware owns the hardening
///     directives that are identical everywhere ('self' as the default source, no plugins, no base
///     tag injection, no framing), and each host adds only the external origins it genuinely loads.
///     That way a new CDN is a one-line configuration change instead of a rewritten policy, and no
///     host can accidentally drop <c>object-src 'none'</c> while editing an unrelated directive.
/// </summary>
public class ContentSecurityPolicyOptions
{
    /// <summary>
    ///     Emit the policy at all. Turning it off still leaves <c>frame-ancestors 'none'</c> in place
    ///     (Security report case 10) - that directive is emitted unconditionally.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Send the policy as <c>Content-Security-Policy-Report-Only</c>: violations are reported to
    ///     the console (and to <see cref="ReportUri" />) but nothing is blocked. Use this to validate
    ///     a new policy against real traffic before enforcing it. Anti-framing stays enforced even in
    ///     report-only mode - the middleware emits a separate enforcing <c>frame-ancestors</c> policy.
    /// </summary>
    public bool ReportOnly { get; set; }

    /// <summary>
    ///     Optional endpoint that receives violation reports.
    /// </summary>
    public string? ReportUri { get; set; }

    /// <summary>
    ///     Allow inline <c>&lt;script&gt;</c> blocks. Off in production - the SPA bundles ship as
    ///     external files, so nothing legitimate needs it and leaving it off is what makes the policy
    ///     an actual XSS mitigation. Development turns it on because the Vite dev server injects an
    ///     inline react-refresh preamble, and Swagger UI bootstraps itself from an inline script.
    /// </summary>
    public bool AllowInlineScripts { get; set; }

    /// <summary>
    ///     Allow <c>eval</c> / <c>new Function</c>. Same reasoning as <see cref="AllowInlineScripts" />:
    ///     development only.
    /// </summary>
    public bool AllowEval { get; set; }

    /// <summary>
    ///     Allow inline <c>&lt;style&gt;</c> blocks and <c>style=""</c> attributes by way of
    ///     <c>'unsafe-inline'</c>. Off: a <c>&lt;style&gt;</c> block is accepted only when it carries
    ///     the response's nonce. See Phase 2 report V16.
    ///
    ///     The portals do not need it. Their own styles ship as stylesheet files, React applies a
    ///     <c>style</c> prop through the DOM rather than as an attribute, and the one library that
    ///     writes <c>&lt;style&gt;</c> blocks at runtime (emotion, under react-select) is handed the
    ///     nonce. It stays available for a page that is not ours to change, such as Swagger UI.
    /// </summary>
    public bool AllowInlineStyles { get; set; }

    /// <summary>Extra sources for <c>script-src</c> (e.g. the reCAPTCHA origins).</summary>
    public string[] ScriptSrc { get; set; } = [];

    /// <summary>Extra sources for <c>style-src</c> (e.g. Google Fonts' stylesheet host).</summary>
    public string[] StyleSrc { get; set; } = [];

    /// <summary>Extra sources for <c>img-src</c>.</summary>
    public string[] ImgSrc { get; set; } = [];

    /// <summary>Extra sources for <c>font-src</c>.</summary>
    public string[] FontSrc { get; set; } = [];

    /// <summary>Extra sources for <c>connect-src</c> (XHR / fetch / WebSocket targets).</summary>
    public string[] ConnectSrc { get; set; } = [];

    /// <summary>Extra sources for <c>frame-src</c> - origins this site is allowed to embed.</summary>
    public string[] FrameSrc { get; set; } = [];

    /// <summary>Extra targets for <c>form-action</c> beyond 'self'.</summary>
    public string[] FormAction { get; set; } = [];

    /// <summary>
    ///     Who may frame this site. 'none' closes Security report case 10; change it only to hand a
    ///     specific origin the right to embed these portals.
    /// </summary>
    public string[] FrameAncestors { get; set; } = ["'none'"];

    /// <summary>
    ///     Add <c>upgrade-insecure-requests</c> on HTTPS responses, so a stray http:// sub-resource is
    ///     fetched over TLS instead of being blocked as mixed content. Skipped on plain-HTTP requests
    ///     because it would make local development unreachable.
    /// </summary>
    public bool UpgradeInsecureRequests { get; set; } = true;

    /// <summary>
    ///     Stands in the built policy wherever the response's nonce belongs. The policy is composed
    ///     once at startup and the nonce is different on every response, so the middleware swaps it
    ///     in as it writes the header.
    /// </summary>
    public const string NoncePlaceholder = "{nonce}";

    /// <summary>
    ///     Builds the policy string. <paramref name="isHttps" /> gates
    ///     <c>upgrade-insecure-requests</c> only.
    /// </summary>
    public string Build(bool isHttps)
    {
        var policy = new StringBuilder();

        // default-src is the fallback for every fetch directive not listed below, so anything we
        // forgot fails closed to same-origin rather than being unrestricted.
        Append(policy, "default-src", ["'self'"]);

        // Locks <base href> so injected markup cannot re-point every relative URL on the page.
        Append(policy, "base-uri", ["'self'"]);

        // No Flash/Java/<object> content anywhere - a classic sandbox-escape vector for XSS.
        Append(policy, "object-src", ["'none'"]);

        Append(policy, "frame-ancestors", FrameAncestors.Length > 0 ? FrameAncestors : ["'none'"]);
        Append(policy, "form-action", ["'self'", .. FormAction]);

        var scriptSources = new List<string> { "'self'" };
        if (AllowInlineScripts) scriptSources.Add("'unsafe-inline'");
        if (AllowEval) scriptSources.Add("'unsafe-eval'");
        scriptSources.AddRange(ScriptSrc);
        Append(policy, "script-src", [.. scriptSources]);

        // A nonce and 'unsafe-inline' are never sent together: a browser that sees a nonce ignores
        // 'unsafe-inline', so the pair would read as permissive while behaving as strict.
        Append(policy, "style-src",
            ["'self'", AllowInlineStyles ? "'unsafe-inline'" : $"'nonce-{NoncePlaceholder}'", .. StyleSrc]);

        // data: for inlined icons, blob: for locally generated previews (file uploads, PDF preview).
        Append(policy, "img-src", ["'self'", "data:", "blob:", .. ImgSrc]);
        Append(policy, "font-src", ["'self'", "data:", .. FontSrc]);

        // 'self' also covers same-origin WebSockets (the SignalR hubs) under CSP level 3.
        Append(policy, "connect-src", ["'self'", .. ConnectSrc]);

        // blob: covers document previews rendered from a downloaded file.
        Append(policy, "frame-src", ["'self'", "blob:", .. FrameSrc]);
        Append(policy, "media-src", ["'self'", "blob:"]);
        Append(policy, "worker-src", ["'self'", "blob:"]);
        Append(policy, "manifest-src", ["'self'"]);

        if (UpgradeInsecureRequests && isHttps) policy.Append("upgrade-insecure-requests; ");

        if (!string.IsNullOrWhiteSpace(ReportUri)) policy.Append("report-uri ").Append(ReportUri).Append("; ");

        return policy.ToString().TrimEnd(' ', ';');
    }

    /// <summary>
    ///     Writes one directive. Blank entries are dropped and repeats are collapsed, so a host that
    ///     lists an origin already present in the baseline does not produce a duplicated policy.
    /// </summary>
    private static void Append(StringBuilder policy, string directive, string[] sources)
    {
        policy.Append(directive);

        var emitted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources)
        {
            if (string.IsNullOrWhiteSpace(source)) continue;
            var trimmed = source.Trim();
            if (!emitted.Add(trimmed)) continue;
            policy.Append(' ').Append(trimmed);
        }

        policy.Append("; ");
    }
}
