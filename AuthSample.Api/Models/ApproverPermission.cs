namespace AuthSample.Api.Models;

/// <summary>
/// Chỉ QLCC được cấp quyền mới có thể phê duyệt cuối cho biểu mẫu NV và QLCT.
/// </summary>
public sealed class ApproverPermission
{
    public int Id { get; set; }

    /// <summary>QLCC được cấp quyền.</summary>
    public int UserId { get; set; }

    /// <summary>Loại biểu mẫu áp dụng.</summary>
    public int TemplateId { get; set; }

    /// <summary>Có quyền phê duyệt cuối.</summary>
    public bool CanApprove { get; set; } = true;

    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
    public FormTemplate Template { get; set; } = null!;
}
