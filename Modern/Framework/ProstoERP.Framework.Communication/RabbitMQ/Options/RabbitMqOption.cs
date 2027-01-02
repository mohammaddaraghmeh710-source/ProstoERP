namespace ProstoERP.Framework.Communication.RabbitMQ.Options;

public class RabbitMqOption
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = "/";
    public List<string> Hostnames { get; set; } = [];
    public int Port { get; set; } = 5672;
    public string ExchangeName { get; set; } = string.Empty;
    public string ConsumerGroup { get; set; } = string.Empty;
}
