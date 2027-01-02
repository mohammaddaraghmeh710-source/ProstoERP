using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Common.Services.Interfaces;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal abstract class LookupService<TEntity, TDetail, TResult, TRequest>(
    ISystemManagementUnitOfWork unitOfWork, IBaseRepository<TEntity> repository,
    IReadOnlyRepository<TEntity> reader, IMapper mapper,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy,
    Expression<Func<TEntity, ICollection<TDetail>>> details,
    Func<string, Expression<Func<TEntity, bool>>> searchByName,
    Action<TEntity, bool> setActive)
    : ReadOnlyLookupService<TEntity, int, TDetail, TResult>(reader, mapper, orderBy, details, searchByName),
        ILookupService<TResult, TRequest>
    where TEntity : class, IBaseEntity<int>, ISoftDelete
    where TDetail : class, IDetails, ISoftDelete
    where TResult : class
{
    public async Task<BaseResponse<TResult>> CreateAsync(TRequest request, CancellationToken token = default)
    {
        var row = Mapper.Map<TEntity>(request);
        repository.Add(row);
        await unitOfWork.SaveChangesAsync(token);
        return BaseResponse<TResult>.Success(Mapper.Map<TResult>(row));
    }

    public Task<BaseResponse<TResult>> UpdateAsync(Guid objectKey, TRequest request, CancellationToken token = default) =>
        ChangeAsync(objectKey, row => Mapper.Map(request, row), token);

    public Task<BaseResponse<TResult>> SetActive(Guid objectKey, CancellationToken token = default) =>
        ChangeAsync(objectKey, row => setActive(row, true), token);

    public Task<BaseResponse<TResult>> SetInactive(Guid objectKey, CancellationToken token = default) =>
        ChangeAsync(objectKey, row => setActive(row, false), token);

    public async Task<BaseResponse<bool>> DeleteAsync(Guid objectKey, CancellationToken token = default)
    {
        var row = await repository.GetSingleOrDefaultAsync(item => item.ObjectKey == objectKey, token: token);
        if (row is null) return BaseResponse<bool>.Error(SharedResource.LookupMissing);

        repository.Delete(row);
        await unitOfWork.SaveChangesAsync(token);
        return BaseResponse<bool>.Success(true);
    }

    private async Task<BaseResponse<TResult>> ChangeAsync(Guid objectKey, Action<TEntity> change, CancellationToken token)
    {
        // Include retired translations for keyed restoration, but never edit a deleted parent.
        var row = await repository.GetSingleOrDefaultAsync(item => item.ObjectKey == objectKey && !item.IsDeleted,
            query => query.IgnoreQueryFilters([nameof(ILocalization), nameof(ISoftDelete)]).Include(Details),
            token);
        if (row is null) return BaseResponse<TResult>.Error(SharedResource.LookupMissing);

        change(row);
        repository.Update(row);
        await unitOfWork.SaveChangesAsync(token);
        return BaseResponse<TResult>.Success(Mapper.Map<TResult>(row));
    }
}
