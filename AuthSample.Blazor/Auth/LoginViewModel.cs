using System.ComponentModel.DataAnnotations;

namespace AuthSample.Blazor.Auth;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [MinLength(2, ErrorMessage = "Tên đăng nhập phải có ít nhất 2 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(3, ErrorMessage = "Mật khẩu phải có ít nhất 3 ký tự.")]
    public string Password { get; set; } = string.Empty;
}
