using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApi.Auth;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers;

[ApiController]
[ApiVersionNeutral]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IReadService<UserDto> _userService;

    public AuthController(IAuthService authService, IReadService<UserDto> userService)
    {
        _authService = authService;
        _userService = userService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto, CancellationToken cancellationToken)
    {
        var auth = await _authService.RegisterAsync(dto, cancellationToken);
        if (auth is null)
            return Conflict(new { error = "A user with this username or email already exists." });
        return Ok(auth);
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> Login(LoginDto dto, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(dto, cancellationToken);
        return result.Status switch
        {
            LoginStatus.Success => Ok(result.Auth),
            LoginStatus.Disabled => StatusCode(StatusCodes.Status403Forbidden,
                new { error = "This account is disabled." }),
            _ => Unauthorized(new { error = "Invalid username or password." })
        };
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var user = await _userService.GetByIdAsync(userId, cancellationToken);
        if (user is null) return Unauthorized();
        return Ok(user);
    }
}
