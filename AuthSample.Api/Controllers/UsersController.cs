using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using AuthSample.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthSample.Api.Controllers;

[ApiController]
[Route("api/users")]
// Cho phép cả Admin và HR thao tác với users
[Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR},{RoleConstants.MiddleManager},{RoleConstants.SeniorManager}")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _userService.GetUsersAsync(cancellationToken);
        return Ok(users);
    }

    [HttpGet("{userId}/account")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> GetUserAccountForEdit(int userId, CancellationToken cancellationToken)
    {
        var account = await _userService.GetUserAccountForEditAsync(userId, cancellationToken);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        return Ok(account);
    }

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var departments = await _userService.GetDepartmentsAsync(cancellationToken);
        return Ok(departments);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.CreateUserAsync(request, User.GetRoles(), cancellationToken);
        if (!result.IsSuccess)
            return ToErrorResult(result);

        return Ok(new { message = "Tạo tài khoản thành công.", userId = result.UserId });
    }

    [HttpPut("{userId}")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> UpdateUser(int userId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateUserAsync(userId, request, User.GetRoles(), cancellationToken);
        if (!result.IsSuccess)
            return ToErrorResult(result);

        return Ok(new { message = "Cập nhật thành công." });
    }

    [HttpDelete("{userId}")]
    [Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.HR}")]
    public async Task<IActionResult> DeleteUser(int userId, CancellationToken cancellationToken)
    {
        var result = await _userService.DeleteUserAsync(userId, User.GetUserIdString(), User.GetRoles(), cancellationToken);
        if (!result.IsSuccess)
            return ToErrorResult(result);

        return Ok(new { message = "Xóa tài khoản thành công." });
    }

    /// <summary>Map ServiceResult lỗi sang HTTP status code tương ứng.</summary>
    private IActionResult ToErrorResult(ServiceResult result) => result.ErrorType switch
    {
        ErrorTypes.NotFound => NotFound(new { message = result.ErrorMessage }),
        ErrorTypes.Conflict => Conflict(new { message = result.ErrorMessage }),
        ErrorTypes.Forbidden => StatusCode(403, new { message = result.ErrorMessage }),
        _ => BadRequest(new { message = result.ErrorMessage })
    };
}
