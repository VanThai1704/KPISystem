using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

public interface ITokenService
{
    LoginResponse CreateToken(User user);
}
