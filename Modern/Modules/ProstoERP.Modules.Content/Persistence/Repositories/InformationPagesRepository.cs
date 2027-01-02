using System.Data;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Modules.Content.Persistence.Legacy;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Persistence.Repositories;

internal sealed class InformationPagesRepository(ProstoERPReadOnlyDbContext context) : IInformationPagesRepository
{
    public Task<IReadOnlyList<InformationPageRow>> GetVisibleAsync(InformationPagesRequest request,
        CancellationToken token) =>
        StoredProcedure.ExecuteAsync(context, "dbo.MobileApi_InfoPages",
            [new("@Actor", SqlDbType.Int) { Value = request.UserID }], InformationPagesLegacyReader.ReadPagesAsync, token);
}
