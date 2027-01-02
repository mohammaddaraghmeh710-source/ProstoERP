using Microsoft.AspNetCore.Http;
using ProstoERP.Contracts.Common.Contracts.Base;

namespace ProstoERP.Modules.SystemManagement.Extensions;

internal static class LookupResponseExtensions
{
    public static IResult ToLookupResult<T>(this BaseResponse<T> response) =>
        response.IsSuccess ? Results.Ok(response) : Results.NotFound(response);
}
