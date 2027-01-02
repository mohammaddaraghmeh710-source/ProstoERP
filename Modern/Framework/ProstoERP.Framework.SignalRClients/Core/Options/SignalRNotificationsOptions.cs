namespace ProstoERP.Framework.SignalRClients.Core.Options;

public class SignalRNotificationsOptions
{
    public string? Endpoint { get; set; }
    public string? AccessToken { get; set; }
    public Dictionary<string, string> Headers { get; set; } = [];
    public bool ValidateServerCertificate { get; set; } = true;
}
