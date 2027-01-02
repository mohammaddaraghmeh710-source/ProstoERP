namespace ProstoERP.Contracts.Common.Contracts.Base;

public sealed record BaseResponse<T>(bool IsSuccess, T? Data, string? Message)
{
    public static BaseResponse<T> Success(T data) => new(true, data, null);
    public static BaseResponse<T> Error(string message) => new(false, default, message);
}
