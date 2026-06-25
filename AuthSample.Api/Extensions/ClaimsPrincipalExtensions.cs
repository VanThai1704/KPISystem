using System.Security.Claims;

namespace AuthSample.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Lấy UserId từ JWT claim. Trả 0 nếu claim không hợp lệ.</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(claim, out var id) ? id : 0;
    }

    /// <summary>Lấy UserId dạng string (dùng cho so sánh xóa tài khoản chính mình).</summary>
    public static string? GetUserIdString(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    /// <summary>Lấy danh sách role từ JWT claims (distinct, case-insensitive).</summary>
    public static List<string> GetRoles(this ClaimsPrincipal user) =>
        user.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
