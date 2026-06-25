using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AuthSample.Blazor.Models;

public sealed class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class RoleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int UserCount { get; set; }
}

public sealed class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? Email { get; set; }
    public string? Title { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public List<string> Roles { get; set; } = new();
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mã nhân viên là bắt buộc.")]
    public string? EmployeeCode { get; set; }

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Phòng ban là bắt buộc.")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Chức vụ là bắt buộc.")]
    public string? Title { get; set; }
    public List<int> RoleIds { get; set; } = new List<int> { 5 }; // Default Employee
}

public sealed class UpdateUserRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? FullName { get; set; }
    public string? EmployeeCode { get; set; }
    public string? Email { get; set; }
    public string? Title { get; set; }
    public int? DepartmentId { get; set; }
    public List<int>? RoleIds { get; set; }
}

public sealed class CreateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
}

public sealed class UpdateDepartmentRequest
{
    public string? Name { get; set; }
    public int? ParentId { get; set; }
}

public sealed class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
}

// ============================
// HR Assignments
// ============================
public sealed class HrUserOptionDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
}

public sealed class UserAccountEditDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? Email { get; set; }
    public int? DepartmentId { get; set; }
    public string? Title { get; set; }
    public List<string> Roles { get; set; } = new();
}

public sealed class HrEmployeeAssignmentDto
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? DepartmentName { get; set; }

    public int? AssignmentId { get; set; }
    public int? HrUserId { get; set; }
    public string? HrName { get; set; }
    public string? DirectManagerName { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
}

public sealed class HrAssignEmployeeRequest
{
    public int EmployeeId { get; set; }
    public int? HrUserId { get; set; }
    public string? Note { get; set; }
}

public sealed class HrAssignmentDto
{
    public int Id { get; set; }
    public int? HrUserId { get; set; }
    public string? HrName { get; set; }
    public string? DirectManagerName { get; set; }
    public string? SeniorManagerName { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
}
