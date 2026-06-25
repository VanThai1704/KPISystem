namespace AuthSample.Api.Models;

/// <summary>
/// Xác định HR nào phụ trách nhân viên hoặc phòng ban nào.
/// </summary>
public sealed class HrAssignment
{
    public int Id { get; set; }
    public int HrUserId { get; set; }
    public string ScopeType { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public int? EmployeeId { get; set; }
    public int? TemplateId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? Note { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User HrUser { get; set; } = null!;
    public Department? Department { get; set; }
    public User? Employee { get; set; }
    public WorkflowTemplate? Template { get; set; }
    public User Creator { get; set; } = null!;
}
