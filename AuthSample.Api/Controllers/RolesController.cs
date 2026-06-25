using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/roles")]
// Cho phép nhiều roles khác nhau (VD: Admin, HR) tuỳ theo nhu cầu nghiệp vụ sau này
[Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
public sealed class RolesController : ControllerBase
{
    private readonly IUserService _userService;

    public RolesController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await _userService.GetRolesAsync(cancellationToken);
        return Ok(roles);
    }
}
