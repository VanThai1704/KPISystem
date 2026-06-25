namespace AuthSample.Api.Models;

public sealed class ServiceResult
{
    public bool IsSuccess { get; init; }
    public int? UserId { get; init; }
    public string? Username { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorType { get; init; }

    public static ServiceResult Success(int userId, string username)
        => new() { IsSuccess = true, UserId = userId, Username = username };

    public static ServiceResult Failure(string message, string? errorType = null)
        => new() { IsSuccess = false, ErrorMessage = message, ErrorType = errorType };
}

/// <summary>Generic result wrapper — thay thế tuple (bool Success, string? ErrorMessage, T? Data).</summary>
public sealed class ServiceResult<T>
{
    public bool IsSuccess { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorType { get; init; }

    public static ServiceResult<T> Ok(T data)
        => new() { IsSuccess = true, Data = data };

    public static ServiceResult<T> Fail(string message, string? errorType = null)
        => new() { IsSuccess = false, ErrorMessage = message, ErrorType = errorType };

    public static ServiceResult<T> NotFound(string message)
        => new() { IsSuccess = false, ErrorMessage = message, ErrorType = ErrorTypes.NotFound };

    public static ServiceResult<T> Forbidden(string? message = null)
        => new() { IsSuccess = false, ErrorMessage = message ?? "Forbidden", ErrorType = ErrorTypes.Forbidden };
}

/// <summary>Result không có data — dùng cho submit/reject/delete.</summary>
public sealed class VoidResult
{
    public bool IsSuccess { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorType { get; init; }

    public static VoidResult Ok()
        => new() { IsSuccess = true };

    public static VoidResult Fail(string message, string? errorType = null)
        => new() { IsSuccess = false, ErrorMessage = message, ErrorType = errorType };

    public static VoidResult NotFound(string message)
        => new() { IsSuccess = false, ErrorMessage = message, ErrorType = ErrorTypes.NotFound };

    public static VoidResult Forbidden(string? message = null)
        => new() { IsSuccess = false, ErrorMessage = message ?? "Forbidden", ErrorType = ErrorTypes.Forbidden };
}
