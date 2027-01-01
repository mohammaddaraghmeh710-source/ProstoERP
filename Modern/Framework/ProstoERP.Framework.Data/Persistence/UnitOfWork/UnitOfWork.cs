using System.Data;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Framework.Data.Persistence.UnitOfWork;

public abstract class UnitOfWork(ProstoERPDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task<TResult> ExecuteAsync<TResult>(IsolationLevel isolation,
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(isolation, cancellationToken);
        try
        {
            var result = await operation(cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            // Disposal rolls back the transaction. Never reuse entities from a failed operation.
            context.ChangeTracker.Clear();
            throw;
        }
    }
}
