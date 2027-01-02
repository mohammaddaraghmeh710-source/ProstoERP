using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProstoERP.Framework.ReCaptcha.Core.Contracts;
using ProstoERP.Framework.ReCaptcha.Interfaces;

namespace ProstoERP.Framework.ReCaptcha.Services;

/// <inheritdoc />
public sealed class GoogleReCaptchaClient(
    IHttpClientFactory httpClientFactory,
    IOptions<ReCaptchaOptions> options,
    ILogger<GoogleReCaptchaClient> logger) : IReCaptchaProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<bool> ValidateAsync(string? token, string action, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        if (!settings.Enabled)
            return true;

        // No token means the caller never solved a challenge. Fail closed: this is the whole control.
        if (string.IsNullOrWhiteSpace(token))
            return false;

        if (string.IsNullOrWhiteSpace(settings.SecretKey))
        {
            // Misconfiguration must not silently disable the control - that is how a security fix
            // quietly stops working. Deny and make the reason findable in the logs.
            logger.LogError("reCAPTCHA is enabled but no SecretKey is configured; denying the request.");
            return false;
        }

        try
        {
            var httpClient = httpClientFactory.CreateClient("ReCaptcha");
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = settings.SecretKey,
                ["response"] = token!
            });

            using var response = await httpClient.PostAsync("siteverify", form, cancellationToken);
            response.EnsureSuccessStatusCode();

            var verification = await response.Content
                .ReadFromJsonAsync<GoogleReCaptchaResponse>(JsonOptions, cancellationToken);

            if (verification is null || !verification.Success)
            {
                logger.LogWarning("reCAPTCHA rejected a token for action {Action}: {ErrorCodes}",
                    action, verification is null ? "no response" : string.Join(",", verification.ErrorCodes));
                return false;
            }

            // The action is checked so a token minted on one form cannot be replayed against another.
            if (!string.Equals(verification.Action, action, StringComparison.Ordinal))
            {
                logger.LogWarning("reCAPTCHA action mismatch: expected {Expected}, token carried {Actual}.",
                    action, verification.Action);
                return false;
            }

            if (verification.Score < settings.MinimumAcceptedScore)
            {
                logger.LogWarning("reCAPTCHA score {Score} is below the configured minimum {Minimum} for {Action}.",
                    verification.Score, settings.MinimumAcceptedScore, action);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            // Google unreachable. This is the only path whose outcome is configurable: denying here
            // would turn a third-party outage into a total login outage, so it defaults to allowing.
            // Every other rejection above is unconditional.
            logger.LogError(ex,
                "reCAPTCHA verification call failed for action {Action}; {Decision} the request per AllowWhenVerificationUnavailable.",
                action, settings.AllowWhenVerificationUnavailable ? "allowing" : "denying");

            return settings.AllowWhenVerificationUnavailable;
        }
    }
}
