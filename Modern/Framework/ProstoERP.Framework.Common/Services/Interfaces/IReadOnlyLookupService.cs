using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Contracts.Data;

namespace ProstoERP.Framework.Common.Services.Interfaces;

public interface IReadOnlyLookupService<TResult>
{
    Task<BaseResponse<TResult>> GetByIdAsync(Guid objectKey, CancellationToken token = default);
    Task<BaseResponse<PagedResult<TResult>>> GetPagedResultAsync(DataGridRequest request, CancellationToken token = default);
}
