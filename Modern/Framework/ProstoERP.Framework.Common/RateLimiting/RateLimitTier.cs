namespace ProstoERP.Framework.Common.RateLimiting;

public sealed class RateLimitTier
{
    public RateLimitTier()
    {
    }

    public RateLimitTier(int permitLimit, int windowSeconds)
    {
        PermitLimit = permitLimit;
        WindowSeconds = windowSeconds;
    }

    public int PermitLimit { get; set; }

    public int WindowSeconds { get; set; }

    public TimeSpan Window => TimeSpan.FromSeconds(WindowSeconds <= 0 ? 60 : WindowSeconds);

    public int EffectivePermitLimit => PermitLimit <= 0 ? 1 : PermitLimit;
}
