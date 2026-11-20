namespace WebApi.Dtos;

public record RoleDto
{
    public int Id { get; init; }
    public string NameRole { get; init; } = null!;
}

public record CreateRoleDto(string NameRole);

public record UpdateRoleDto(string NameRole);

public record PatchRoleDto(string? NameRole);
