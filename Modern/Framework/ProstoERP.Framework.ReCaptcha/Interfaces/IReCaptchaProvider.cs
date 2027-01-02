namespace ProstoERP.Framework.ReCaptcha.Interfaces;

public interface IReCaptchaProvider
{
    /// <summary>True when reCAPTCHA is switched off, or the token is genuine, scores above the
    /// configured threshold and was minted for <paramref name="action"/>.</summary>
    Task<bool> ValidateAsync(string? token, string action, CancellationToken cancellationToken = default);
}
