using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/hr/dashboard")]
[Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
public sealed class HrDashboardController : ControllerBase
{
    private readonly IHrDashboardService _hrDashboardService;

    public HrDashboardController(IHrDashboardService hrDashboardService)
    {
        _hrDashboardService = hrDashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] int? periodId,
        [FromQuery] int? departmentId,
        [FromQuery] string? targetRole,
        CancellationToken cancellationToken)
    {
        var data = await _hrDashboardService.GetDashboardAsync(
            User.GetUserId(),
            User.GetRoles(),
            periodId,
            departmentId,
            targetRole,
            cancellationToken);

        return Ok(data);
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] int? periodId,
        [FromQuery] int? departmentId,
        [FromQuery] string? targetRole,
        CancellationToken cancellationToken)
    {
        var bytes = await _hrDashboardService.ExportExcelAsync(
            User.GetUserId(),
            User.GetRoles(),
            periodId,
            departmentId,
            targetRole,
            cancellationToken);

        var fileName = $"bao-cao-kpi-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
