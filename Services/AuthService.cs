using AutoMapper;
using Microsoft.AspNetCore.Identity;
using WebApi.Auth;
using WebApi.Dtos;
using WebApi.Models;
using WebApi.Repositories;

namespace WebApi.Services;

public interface IAuthService
{
    Task<AuthResponseDto?> RegisterAsync(RegisterDto dto, CancellationToken ct);
    Task<LoginResult> LoginAsync(LoginDto dto, CancellationToken ct);
}

public class AuthService(
    IRepository<User> users,
    IRepository<Role> roles,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokens,
    IMapper mapper) : IAuthService
{
    public async Task<AuthResponseDto?> RegisterAsync(RegisterDto dto, CancellationToken ct)
    {
        if (await users.FirstOrDefaultAsync(u => u.Username == dto.Username || u.Email == dto.Email, ct) is not null)
            return null;

        var role = await roles.FirstOrDefaultAsync(r => r.NameRole == Roles.Customer, ct)
            ?? throw new InvalidOperationException($"Role \"{Roles.Customer}\" was not found in the database.");

        var user = new User
        {
            Username = dto.Username,
            Email = dto.Email,
            RoleId = role.Id,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);

        users.Add(user);
        await users.SaveChangesAsync();

        return CreateResponse(user);
    }

    public async Task<LoginResult> LoginAsync(LoginDto dto, CancellationToken ct)
    {
        var user = await users.FirstOrDefaultAsync(u => u.Username == dto.Username, ct);
        if (user is null || !VerifyPassword(user, dto.Password))
            return new LoginResult(LoginStatus.InvalidCredentials);

        if (!user.IsActive)
            return new LoginResult(LoginStatus.Disabled);

        return new LoginResult(LoginStatus.Success, CreateResponse(user));
    }

    private bool VerifyPassword(User user, string password)
    {
        try
        {
            return passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
                != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private AuthResponseDto CreateResponse(User user)
    {
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponseDto(token, expiresAt, mapper.Map<UserDto>(user));
    }
}
