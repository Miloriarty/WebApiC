using System.Text.Json.Serialization;
using WebApi.Auth;

namespace WebApi.Dtos;

public record UserDto : IOwnedResource
{
    public int Id { get; init; }
    public string Username { get; init; } = null!;
    public string Email { get; init; } = null!;
    public DateTime CreatedAt { get; init; }
    public bool IsActive { get; init; }
    public RoleDto Role { get; init; } = null!;

    [JsonIgnore]
    public int OwnerId => Id;
}

public record UserShortDto
{
    public int Id { get; init; }
    public string Username { get; init; } = null!;
    public string Email { get; init; } = null!;
}

public record CreateUserDto(string Username, string Password, string Email, int RoleId, bool IsActive = true);

public record UpdateUserDto(string Username, string Password, string Email, int RoleId, bool IsActive = true);

public record PatchUserDto(string? Username, string? Password, string? Email, int? RoleId, bool? IsActive);
