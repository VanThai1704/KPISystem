using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/hr-assignments")]
[Authorize]
public sealed class HrAssignmentsController : ControllerBase
{
    private readonly IHrAssignmentService _hrAssignmentService;

    public HrAssignmentsController(IHrAssignmentService hrAssignmentService)
    {
        _hrAssignmentService = hrAssignmentService;
    }

    // GET /api/hr-assignments/hr-users
    [HttpGet("hr-users")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<ActionResult<List<HrUserOptionDto>>> GetHrUsers(CancellationToken cancellationToken)
    {
        var hrs = await _hrAssignmentService.GetHrUsersAsync(cancellationToken);
        return Ok(hrs);
    }

    // GET /api/hr-assignments/employees?scope=mine|all
    [HttpGet("employees")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<ActionResult<List<HrEmployeeAssignmentDto>>> GetEmployees([FromQuery] string scope = "all", CancellationToken cancellationToken = default)
    {
        var employees = await _hrAssignmentService.GetEmployeesAsync(scope, User.GetUserId(), User.GetRoles(), cancellationToken);
        return Ok(employees);
    }

    // GET /api/hr-assignments/my-hr
    [HttpGet("my-hr")]
    public async Task<ActionResult<HrAssignmentDto?>> GetMyHr(CancellationToken cancellationToken)
    {
        var assignment = await _hrAssignmentService.GetMyHrAsync(User.GetUserId(), cancellationToken);
        return Ok(assignment);
    }

    // POST /api/hr-assignments/assign
    [HttpPost("assign")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> AssignEmployee([FromBody] HrAssignEmployeeRequest request, CancellationToken cancellationToken)
    {
        var (success, message) = await _hrAssignmentService.AssignEmployeeAsync(request, User.GetUserId(), User.GetRoles(), cancellationToken);

        if (!success)
            return BadRequest(new { message });

        return Ok(new { message });
    }
}
