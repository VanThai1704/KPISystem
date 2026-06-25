using System.Security.Claims;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

public static class UserDisplayHelper
{
    public static string FormatPersonName(string? fullName, string? employeeCode)
    {
        var name = string.IsNullOrWhiteSpace(fullName) ? "—" : fullName.Trim();
        var code = employeeCode?.Trim();
        return string.IsNullOrWhiteSpace(code) ? name : $"{name} · {code}";
    }

    public static string FormatPersonName(UserDto? user) =>
        user == null ? "—" : FormatPersonName(user.FullName, user.EmployeeCode);

    public static string FormatPersonName(ManagerOptionDto? option) =>
        option == null ? "—" : FormatPersonName(option.Name, option.EmployeeCode);

    public static string FormatPersonName(HrUserOptionDto? option) =>
        option == null ? "—" : FormatPersonName(option.FullName, option.EmployeeCode);

    public static string FormatUserLabel(UserDto? user) =>
        FormatPersonName(user);

    public static string FormatFromClaims(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
            return "";

        return FormatPersonName(
            user.FindFirst("full_name")?.Value ?? user.FindFirst(ClaimTypes.Name)?.Value,
            user.FindFirst("employee_code")?.Value);
    }
}
