namespace AuthSample.Api.Models;

/// <summary>
/// Xác định QLTT và QLCC cho từng đối tượng được đánh giá (nhân viên hoặc QL cấp trung).
/// Khi thay đổi, không xóa bản ghi cũ — set effective_to và tạo bản ghi mới.
/// </summary>
public sealed class ReportingLine
{
    public int Id { get; set; }

    /// <summary>Người được đánh giá / được quản lý (NV hoặc QL cấp trung).</summary>
    public int EmployeeId { get; set; }

    /// <summary>QLTT — user role MiddleManager, nullable.</summary>
    public int? MiddleManagerId { get; set; }

    /// <summary>Quản lý cấp cao (QLCC), nullable.</summary>
    public int? SeniorManagerId { get; set; }

    /// <summary>Ngày bắt đầu hiệu lực.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Ngày kết thúc hiệu lực (null = hiện tại).</summary>
    public DateOnly? EffectiveTo { get; set; }

    // Navigation
    public User Employee { get; set; } = null!;
    public User? MiddleManager { get; set; }
    public User? SeniorManager { get; set; }
}
