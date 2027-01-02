using System.Data;
using System.Data.Common;
using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Modules.Content.Core;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Persistence.Repositories;

internal sealed class InformationPagesRepository(ProstoERPReadOnlyDbContext context) : IInformationPagesRepository
{
    public Task<IReadOnlyList<InformationPage>> GetVisibleAsync(InformationPagesRequest request,
        CancellationToken token) =>
        StoredProcedure.ExecuteAsync(context, "dbo.MobileApi_InfoPages",
            [new("@Actor", SqlDbType.Int) { Value = request.UserID }], ReadPagesAsync, token);

    internal static async Task<IReadOnlyList<InformationPage>> ReadPagesAsync(DbDataReader reader, CancellationToken token)
    {
        // Keep the procedure's page order. The second result contains the expanded roles for each page.
        var pages = new List<InformationPage>();
        var rolesByPage = new Dictionary<int, List<int>>();
        while (await reader.ReadAsync(token))
        {
            var id = reader.GetInt32("ID");
            var roles = new List<int>();
            rolesByPage.Add(id, roles);
            pages.Add(new InformationPage
            {
                Id = id,
                TitleAr = reader.GetString("Title_Ar"),
                TitleEn = reader.GetString("Title_En"),
                SummaryAr = reader.GetString("Summary_Ar"),
                SummaryEn = reader.GetString("Summary_En"),
                DetailsAr = reader.GetString("Details_Ar"),
                DetailsEn = reader.GetString("Details_En"),
                ItemOrder = reader.GetInt32("Item_Order"),
                IsPublished = reader.GetBoolean("IsPublished"),
                PublishMode = reader.GetString("PublishMode"),
                StartUtc = ReadOptionalUtc(reader, "StartUtc"),
                EndUtc = ReadOptionalUtc(reader, "EndUtc"),
                VersionNumber = reader.GetInt32("VersionNumber"),
                CreatedUtc = DateTime.SpecifyKind(reader.GetDateTime("CreatedUtc"), DateTimeKind.Utc),
                ModifiedUtc = ReadOptionalUtc(reader, "ModifiedUtc"),
                AllUserTypes = reader.GetBoolean("AllUserTypes"),
                AccessRevision = reader.GetInt32("AccessRevision"),
                UserTypeIds = roles
            });
        }

        if (!await reader.NextResultAsync(token))
            throw new DataException("Missing information page audience result.");

        while (await reader.ReadAsync(token))
        {
            if (rolesByPage.TryGetValue(reader.GetInt32("PageID"), out var roles))
                roles.Add(reader.GetInt32("UserTypeID"));
        }

        // Finish the batch, including the procedure's final COMMIT, before returning success.
        while (await reader.NextResultAsync(token)) { }
        return pages;
    }

    private static DateTime? ReadOptionalUtc(DbDataReader reader, string column) =>
        reader.IsDBNull(column) ? null : DateTime.SpecifyKind(reader.GetDateTime(column), DateTimeKind.Utc);
}
