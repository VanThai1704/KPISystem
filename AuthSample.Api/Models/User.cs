namespace AuthSample.Api.Models;

public sealed class User
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Họ và tên đầy đủ.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Mã nhân viên.</summary>
    public string? EmployeeCode { get; set; }

    /// <summary>Email (có thể dùng thay Username sau này).</summary>
    public string? Email { get; set; }

    /// <summary>Phòng ban hiện tại.</summary>
    public int? DepartmentId { get; set; }

    /// <summary>Chức vụ.</summary>
    public string? Title { get; set; }

    public ICollection<Role> Roles { get; set; } = new List<Role>();

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public Department? Department { get; set; }
}
