namespace AuthSample.Api.Models;

/// <summary>Giá trị chuẩn cho ServiceResult.ErrorType — tránh magic string.</summary>
public static class ErrorTypes
{
    public const string BadRequest = "BadRequest";
    public const string NotFound = "NotFound";
    public const string Conflict = "Conflict";
    public const string Forbidden = "Forbidden";
    public const string InternalServerError = "InternalServerError";
}
