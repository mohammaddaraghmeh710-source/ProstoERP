using ProstoERP.Contracts.Common.Mobile;

namespace ProstoERP.Framework.Common.Mobile;

public interface IEmployeeSessionStore
{
    Task<EmployeeSession?> AuthenticateAsync(byte[] tokenHash, int idleMinutes, CancellationToken cancellationToken);
}
