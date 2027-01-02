using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace ProstoERP.Framework.Common.Mobile;

public static class MobileResponse
{
    // Keep the original casing and explicit null values without changing other API endpoints.
    public static IResult Json<T>(T body, int status = StatusCodes.Status200OK) =>
        Results.Json(body, JsonSerializerOptions.Default, statusCode: status);

    public static IResult Error(int status, string code, string message) =>
        Json(new { Success = false, Error = new { Code = code, Message = message } }, status);
}
