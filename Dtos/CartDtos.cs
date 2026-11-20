using System.Text.Json.Serialization;
using WebApi.Auth;

namespace WebApi.Dtos;

public record CartDto : IOwnedResource
{
    public int Id { get; init; }
    public DateTime CreatedAt { get; init; }
    public UserShortDto User { get; init; } = null!;
    public List<CartItemDto> Items { get; init; } = new();

    [JsonIgnore]
    public int OwnerId => User.Id;
}

public record CreateCartDto(int IdUser);

public record UpdateCartDto(int IdUser);

public record PatchCartDto(int? IdUser);
