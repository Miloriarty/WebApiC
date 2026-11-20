using System.ComponentModel.DataAnnotations;

namespace WebApi.Dtos;

public record RegisterDto(
    [Required, StringLength(100, MinimumLength = 3)] string Username,
    [Required, EmailAddress, StringLength(150)] string Email,
    [Required, StringLength(100, MinimumLength = 6)] string Password);

public record LoginDto([Required] string Username, [Required] string Password);

public record AuthResponseDto(string AccessToken, DateTime ExpiresAt, UserDto User);

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    Disabled
}

public record LoginResult(LoginStatus Status, AuthResponseDto? Auth = null);
