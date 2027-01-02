using System.Data;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;

namespace ProstoERP.Framework.Data.Persistence.UnitOfWork;

public abstract class UnitOfWork(ProstoERPDbContext context) : IUnitOfWork
{
    protected virtual Task<int> PersistAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);

    protected virtual Task OnCommittedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        var count = await PersistAsync(cancellationToken);
        if (context.Database.CurrentTransaction == null && System.Transactions.Transaction.Current == null)
            await OnCommittedAsync(cancellationToken);
        return count;
    }

    public async Task<TResult> ExecuteAsync<TResult>(IsolationLevel isolation,
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        TResult result;
        await using var transaction = await context.Database.BeginTransactionAsync(isolation, cancellationToken);
        try
        {
            result = await operation(cancellationToken);
            await PersistAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            // Disposal rolls back the transaction. Never reuse entities from a failed operation.
            context.ChangeTracker.Clear();
            throw;
        }

        // Delivery failures after commit cannot roll back the completed transaction.
        await OnCommittedAsync(cancellationToken);
        return result;
    }
}
