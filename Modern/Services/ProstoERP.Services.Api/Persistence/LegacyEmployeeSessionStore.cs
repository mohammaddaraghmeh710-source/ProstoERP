using System.Data;
using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Framework.Common.Mobile;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Repositories;

namespace ProstoERP.Services.Api.Persistence;

// Temporary authentication adapter. Authenticate refreshes LastSeenUtc and ExpiresUtc atomically.
internal sealed class LegacyEmployeeSessionStore(ProstoERPDbContext context) : IEmployeeSessionStore
{
    public Task<EmployeeSession?> AuthenticateAsync(byte[] tokenHash, int idleMinutes, CancellationToken cancellationToken) =>
        StoredProcedure.ExecuteAsync<EmployeeSession?>(context, "dbo.MobileApi_Authenticate",
        [
            new("@TokenHash", SqlDbType.Binary, 32) { Value = tokenHash },
            new("@IdleMinutes", SqlDbType.Int) { Value = idleMinutes }
        ],
        async (reader, token) =>
        {
            if (!await reader.ReadAsync(token))
                return null;

            return new EmployeeSession(reader.GetInt32(reader.GetOrdinal("UserID")),
                DateTime.SpecifyKind(reader.GetDateTime(reader.GetOrdinal("ExpiresAt")), DateTimeKind.Utc),
                DateTime.SpecifyKind(reader.GetDateTime(reader.GetOrdinal("AbsoluteExpiresAt")), DateTimeKind.Utc));
        }, cancellationToken);
}
