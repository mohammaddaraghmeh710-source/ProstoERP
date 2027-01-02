namespace ProstoERP.Framework.Email.SMTPClient.Options;

public class SmtpClientOption
{
    public string Host { get; set; } = null!;
    public string? Domain { get; set; }
    public string DisplayName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Secret { get; set; } = null!;
    public int Port { get; set; }
    public bool EnableSsl { get; set; }

    /// <summary>
    /// How long a send may block before it is abandoned. Keeps an unreachable mail host (for example on a
    /// server with no internet access) from stalling the caller for the SmtpClient default of 100 seconds.
    /// </summary>
    public int TimeoutMilliseconds { get; set; } = 10000;
}
