namespace AuthSample.Api.Models;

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
