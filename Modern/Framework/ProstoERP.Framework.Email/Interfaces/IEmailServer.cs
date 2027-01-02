using ProstoERP.Framework.Email.Core.Contracts;

namespace ProstoERP.Framework.Email.Interfaces;

public interface IEmailServer
{
    Task<bool> SendEmail(MessageContract messageContract);
}
