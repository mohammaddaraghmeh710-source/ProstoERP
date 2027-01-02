using ProstoERP.Framework.Sms.Core.Contract;

namespace ProstoERP.Framework.Sms.Interfaces;

public interface ISmsProvider
{
    Task<bool> SendAsync(SmsContract smsContract);
}
