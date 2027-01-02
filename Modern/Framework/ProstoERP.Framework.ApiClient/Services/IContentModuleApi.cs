using ProstoERP.Contracts.Content.InformationPages;
using Refit;

namespace ProstoERP.Framework.ApiClient.Services;

public interface IContentModuleApi
{
    [Get("/api/Get_InfoPages")]
    Task<ApiResponse<InformationPagesResponse>> GetInformationPagesAsync(
        [Header("Authorization")] string authorization, CancellationToken cancellationToken = default);
}
