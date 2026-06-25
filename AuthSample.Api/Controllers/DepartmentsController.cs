using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize(Roles = $"{RoleConstants.Admin}")]
public sealed class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentsController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var departments = await _departmentService.GetDepartmentsAsync(cancellationToken);
        return Ok(departments);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDepartment(int id, CancellationToken cancellationToken)
    {
        var dept = await _departmentService.GetDepartmentAsync(id, cancellationToken);
        if (dept == null) return NotFound();
        return Ok(dept);
    }

    [HttpPost]
    public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var (success, message, departmentId) = await _departmentService.CreateDepartmentAsync(request, cancellationToken);
        if (!success)
        {
            if (message.Contains("đã tồn tại")) return Conflict(new { message });
            return BadRequest(new { message });
        }
        return Ok(new { message, departmentId });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateDepartment(int id, [FromBody] UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var (success, message) = await _departmentService.UpdateDepartmentAsync(id, request, cancellationToken);
        if (!success)
        {
            if (message.Contains("Không tìm thấy")) return NotFound(new { message });
            return BadRequest(new { message });
        }
        return Ok(new { message });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteDepartment(int id, CancellationToken cancellationToken)
    {
        var (success, message) = await _departmentService.DeleteDepartmentAsync(id, cancellationToken);
        if (!success)
        {
            if (message.Contains("Không tìm thấy")) return NotFound(new { message });
            return BadRequest(new { message });
        }
        return Ok(new { message });
    }
}
