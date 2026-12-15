namespace TekniTek.Api.Contracts;

public sealed record ApiError(string Code, string Message);

public sealed record Result<T>(T? Value, ApiError? Error)
{
    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Failure(string code, string message) => new(default, new ApiError(code, message));
}

