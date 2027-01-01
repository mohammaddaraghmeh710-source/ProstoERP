using System.Data;

namespace ProstoERP.Framework.Data.Persistence.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<TResult> ExecuteAsync<TResult>(IsolationLevel isolation,
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken);
}
