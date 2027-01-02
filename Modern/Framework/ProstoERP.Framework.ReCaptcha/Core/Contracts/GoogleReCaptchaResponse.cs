using System.Text.Json.Serialization;

namespace ProstoERP.Framework.ReCaptcha.Core.Contracts;

/// <summary>The siteverify response documented at https://developers.google.com/recaptcha/docs/verify.</summary>
public class GoogleReCaptchaResponse
{
    public bool Success { get; set; }

    [JsonPropertyName("challenge_ts")]
    public DateTimeOffset ChallengeTs { get; set; }

    public string? Hostname { get; set; }

    /// <summary>v3 only: 1.0 is very likely human, 0.0 very likely a bot.</summary>
    public double Score { get; set; }

    /// <summary>v3 only: the action the token was minted for. Must match, or a token
    /// harvested from one form could be replayed against another.</summary>
    public string? Action { get; set; }

    [JsonPropertyName("error-codes")]
    public IReadOnlyCollection<string> ErrorCodes { get; set; } = [];
}
