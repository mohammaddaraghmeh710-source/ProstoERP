using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ProstoERP.Framework.Data.Persistence.Repositories;

public static class StoredProcedure
{
    // The owning adapter supplies a fixed procedure name and consumes every result set
    // before the reader closes. EF owns the connection and any ambient EF transaction.
    public static async Task<TResult> ExecuteAsync<TResult>(DbContext context, string procedure,
        IReadOnlyList<SqlParameter> parameters,
        Func<DbDataReader, CancellationToken, Task<TResult>> read,
        CancellationToken cancellationToken)
    {
        var database = context.Database;
        await database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = database.GetDbConnection().CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = procedure;
            command.Transaction = database.CurrentTransaction?.GetDbTransaction();
            if (database.GetCommandTimeout() is int timeout)
                command.CommandTimeout = timeout;

            foreach (var parameter in parameters)
                command.Parameters.Add(parameter);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await read(reader, cancellationToken);
        }
        finally
        {
            await database.CloseConnectionAsync();
        }
    }
}
