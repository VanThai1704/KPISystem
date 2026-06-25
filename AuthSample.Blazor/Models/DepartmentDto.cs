namespace AuthSample.Blazor.Models;

public sealed class DepartmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
    public int ChildrenCount { get; set; }
    public int UserCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
