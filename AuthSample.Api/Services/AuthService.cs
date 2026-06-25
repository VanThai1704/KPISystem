using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

public sealed class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim();

        var user = await _dbContext.Users
            .Include(x => x.Roles)
            .SingleOrDefaultAsync(x => x.Username == normalizedUsername, cancellationToken);

        if (user is null)
        {
            return null;
        }

        return _passwordHasher.Verify(request.Password, user.PasswordHash)
            ? _tokenService.CreateToken(user)
            : null;
    }
}
