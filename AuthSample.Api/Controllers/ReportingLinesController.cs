using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/reporting-lines")]
[Authorize]
public sealed class ReportingLinesController : ControllerBase
{
    private readonly IReportingLineService _reportingLineService;

    public ReportingLinesController(IReportingLineService reportingLineService)
    {
        _reportingLineService = reportingLineService;
    }

    /// <summary>Phân công QLTT/QLCC cho nhân viên (role Employee).</summary>
    [HttpGet("nhan-vien")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR},{RoleConstants.MiddleManager},{RoleConstants.SeniorManager}")]
    public async Task<ActionResult<List<ReportingLineEmployeeDto>>> GetNhanVien(
        [FromQuery] string scope = "all",
        CancellationToken cancellationToken = default)
    {
        var data = await _reportingLineService.GetNhanVienAssignmentsAsync(
            scope, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(data);
    }

    /// <summary>Phân công QLTT/QLCC cho QL cấp trung (chỉ MiddleManager, không Employee).</summary>
    [HttpGet("ql-cap-trung")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR},{RoleConstants.MiddleManager},{RoleConstants.SeniorManager}")]
    public async Task<ActionResult<List<ReportingLineEmployeeDto>>> GetQlCapTrung(
        [FromQuery] string scope = "all",
        CancellationToken cancellationToken = default)
    {
        var data = await _reportingLineService.GetQlCapTrungAssignmentsAsync(
            scope, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(data);
    }

    /// <summary>Phân công QLTT/QLCC cho QL cấp cao (chỉ SeniorManager, không MiddleManager hay Employee).</summary>
    [HttpGet("ql-cap-cao")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR},{RoleConstants.MiddleManager},{RoleConstants.SeniorManager}")]
    public async Task<ActionResult<List<ReportingLineEmployeeDto>>> GetQlCapCao(
        [FromQuery] string scope = "all",
        CancellationToken cancellationToken = default)
    {
        var data = await _reportingLineService.GetQlCapCaoAssignmentsAsync(
            scope, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(data);
    }

    [HttpGet("managers/{roleName}")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<ActionResult<List<ManagerOptionDto>>> GetManagerOptions(string roleName, CancellationToken cancellationToken = default)
    {
        var data = await _reportingLineService.GetManagerOptionsAsync(roleName, cancellationToken);
        return Ok(data);
    }

    [HttpPost("assign")]
    [Authorize(Roles = RoleConstants.Admin)]
    public async Task<IActionResult> AssignManager([FromBody] AssignManagerRequest request, CancellationToken cancellationToken = default)
    {
        var (success, message) = await _reportingLineService.AssignManagerAsync(request, User.GetUserId(), User.GetRoles(), cancellationToken);

        if (!success)
            return BadRequest(new { message });

        return Ok(new { message });
    }
}
