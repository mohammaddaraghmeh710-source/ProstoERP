namespace ProstoERP.Framework.SignalRClients.Core.Contracts;

public class NotificationPayload
{
    public string Title { get; set; } = null!;
    public string? Body { get; set; }
    public Dictionary<string, string> Data { get; set; } = [];
}
