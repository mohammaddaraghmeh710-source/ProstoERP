namespace ProstoERP.Framework.ReCaptcha.Core.Contracts;

/// <summary>
///     Google reCAPTCHA v3 configuration, bound from the "ReCaptcha" section of appsettings.json.
///     Everything is configuration-driven so the keys, the score threshold and the master switch can
///     be changed per environment without a rebuild. See Security report case 07.
/// </summary>
public class ReCaptchaOptions
{
    /// <summary>
    ///     Master switch. When false the backend skips verification and the portals hide the widget,
    ///     so the two can never disagree. Defaults to true: an absent setting fails closed.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Google's siteverify base address.</summary>
    public string BaseUrl { get; set; } = "https://www.google.com/recaptcha/api/";

    /// <summary>
    ///     Public key rendered by the portals. Served to the SPAs through the Account/SecuritySettings
    ///     endpoint rather than baked into the bundle, so rotating it is a config change.
    /// </summary>
    public string SiteKey { get; set; } = string.Empty;

    /// <summary>Private key used for server-side verification. Never leaves the API.</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    ///     v3 returns a 0.0-1.0 score rather than a pass/fail. Anything below this is treated as a bot.
    ///     0.5 is Google's suggested starting point.
    /// </summary>
    public double MinimumAcceptedScore { get; set; } = 0.5;

    /// <summary>
    ///     What to do when Google itself cannot be reached (timeout, DNS, outage).
    ///     <c>true</c> (default) lets the request through, so a third-party outage cannot lock every
    ///     user out of both portals. <c>false</c> denies instead - stricter, but it means Google's
    ///     availability becomes a hard dependency of logging in.
    ///     This only covers transport failures: a token that is missing, forged, low-scoring or minted
    ///     for the wrong action is always rejected regardless of this setting.
    /// </summary>
    public bool AllowWhenVerificationUnavailable { get; set; } = true;

    public bool UseProxy { get; set; }

    public string? ProxyUrl { get; set; }

    public int TimeoutSeconds { get; set; } = 10;
}
