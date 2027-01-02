namespace ProstoERP.Framework.Common.RateLimiting;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;

    public RateLimitTier Sensitive { get; set; } = new(5, 60);

    public RateLimitTier Anonymous { get; set; } = new(60, 60);

    public RateLimitTier Integration { get; set; } = new(5, 60);

    public RateLimitTier Authenticated { get; set; } = new(30, 60);

    public RateLimitTier Create { get; set; } = new(10, 60);

    public RateLimitTier CreateSustained { get; set; } = new(60, 3600);

    public RateLimitTier Upload { get; set; } = new(10, 60);

    public RateLimitTier Download { get; set; } = new(60, 60);
}
