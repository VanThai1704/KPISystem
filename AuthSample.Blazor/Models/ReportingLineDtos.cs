namespace AuthSample.Blazor.Models;

public sealed class ReportingLineEmployeeDto
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? DepartmentName { get; set; }
    public string? Title { get; set; }

    public int? MiddleManagerId { get; set; }
    public string? MiddleManagerName { get; set; }

    public int? SeniorManagerId { get; set; }
    public string? SeniorManagerName { get; set; }
}

public sealed class ManagerOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
}

public sealed class AssignManagerRequest
{
    public int EmployeeId { get; set; }
    public int? MiddleManagerId { get; set; }
    public int? SeniorManagerId { get; set; }
}
