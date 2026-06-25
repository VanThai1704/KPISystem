namespace AuthSample.Api.Models;

/// <summary>
/// Cây tổ chức phòng ban, hỗ trợ cấu trúc nhiều tầng.
/// </summary>
public sealed class Department
{
    public int Id { get; set; }

    /// <summary>Tên phòng ban.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Phòng ban cấp cha (nullable — null = phòng ban gốc).</summary>
    public int? ParentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Department? Parent { get; set; }
    public ICollection<Department> Children { get; set; } = new List<Department>();
    public ICollection<User> Users { get; set; } = new List<User>();
}
