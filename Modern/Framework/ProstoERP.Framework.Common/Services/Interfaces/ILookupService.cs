using ProstoERP.Contracts.Common.Contracts.Base;

namespace ProstoERP.Framework.Common.Services.Interfaces;

public interface ILookupService<TResult, in TRequest> : IReadOnlyLookupService<TResult>
{
    Task<BaseResponse<TResult>> CreateAsync(TRequest request, CancellationToken token = default);
    Task<BaseResponse<TResult>> UpdateAsync(Guid objectKey, TRequest request, CancellationToken token = default);
    Task<BaseResponse<bool>> DeleteAsync(Guid objectKey, CancellationToken token = default);
    Task<BaseResponse<TResult>> SetActive(Guid objectKey, CancellationToken token = default);
    Task<BaseResponse<TResult>> SetInactive(Guid objectKey, CancellationToken token = default);
}
