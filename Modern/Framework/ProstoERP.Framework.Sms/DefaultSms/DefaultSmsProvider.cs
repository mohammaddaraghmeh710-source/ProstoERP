using ProstoERP.Framework.Sms.Core.Contract;
using ProstoERP.Framework.Sms.Interfaces;

namespace ProstoERP.Framework.Sms.DefaultSms;

public class DefaultSmsProvider : ISmsProvider
{
    public Task<bool> SendAsync(SmsContract smsContract)
    {
        return Task.FromResult(false);
    }
}
