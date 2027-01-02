using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using ProstoERP.Framework.Email.Core.Contracts;
using ProstoERP.Framework.Email.Interfaces;
using ProstoERP.Framework.Email.SMTPClient.Options;

namespace ProstoERP.Framework.Email.SMTPClient;

public class SmtpClient : IEmailServer, IDisposable
{
    private readonly SmtpClientOption _smtpClientOption;

    public SmtpClient(IOptions<SmtpClientOption> smtpClientOption)
    {
        _smtpClientOption = smtpClientOption.Value;
        _smtpClient = new System.Net.Mail.SmtpClient(_smtpClientOption.Host)
        {
            Credentials = new NetworkCredential(_smtpClientOption.UserName, _smtpClientOption.Secret,
                _smtpClientOption.Domain),
            Port = _smtpClientOption.Port,
            EnableSsl = _smtpClientOption.EnableSsl,
            Timeout = _smtpClientOption.TimeoutMilliseconds
        };
    }

    private System.Net.Mail.SmtpClient _smtpClient { get; }

    public Task<bool> SendEmail(MessageContract messageContract)
    {
        try
        {
            using var newMail = new MailMessage();
            newMail.From = new MailAddress(_smtpClientOption.Email, _smtpClientOption.DisplayName);
            foreach (var email in messageContract.To) newMail.To.Add(email);
            newMail.Subject = messageContract.Subject;
            newMail.IsBodyHtml = true;
            newMail.Body = messageContract.Body;
            _smtpClient.Send(newMail);
            return Task.FromResult(true);
        }
        catch (SmtpException)
        {
            return Task.FromResult(false);
        }
    }

    public void Dispose() => _smtpClient.Dispose();
}
