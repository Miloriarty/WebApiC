using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using WebApi.Auth;

namespace WebApi.Dtos;

public record ReservationDto : IOwnedResource
{
    public int Id { get; init; }
    public UserShortDto User { get; init; } = null!;
    public ProductShortDto Product { get; init; } = null!;
    public int Quantity { get; init; }
    public DateTime ReservedAt { get; init; }
    public DateTime? ReleasedAt { get; init; }
    public bool IsActive { get; init; }

    [JsonIgnore]
    public int OwnerId => User.Id;
}

public record CreateReservationDto(
    int UserId,
    int ProductId,
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero")] int Quantity);
