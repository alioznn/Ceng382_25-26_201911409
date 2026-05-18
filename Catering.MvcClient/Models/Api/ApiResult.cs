namespace Catering.MvcClient.Models.Api;

public sealed record ApiResult<T>(bool Ok, T? Data, string? ErrorMessage, int StatusCode)
{
    public static ApiResult<T> Success(T data, int statusCode = 200) =>
        new(true, data, null, statusCode);

    public static ApiResult<T> Fail(string? message, int statusCode) =>
        new(false, default, message, statusCode);
}
