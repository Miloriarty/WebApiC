using System.Text.Json.Serialization;
using WebApi.Auth;

namespace WebApi.Dtos;

public record OrderDto : IOwnedResource
{
    public int Id { get; init; }
    public DateTime OrderDate { get; init; }
    public string OrderStatus { get; init; } = null!;
    public decimal TotalAmount { get; init; }
    public UserShortDto User { get; init; } = null!;
    public List<OrderItemDto> Items { get; init; } = new();

    [JsonIgnore]
    public int OwnerId => User.Id;
}

public record CreateOrderDto(int IdUser, string OrderStatus, decimal TotalAmount);

public record UpdateOrderDto(int IdUser, string OrderStatus, decimal TotalAmount);

public record PatchOrderDto(int? IdUser, DateTime? OrderDate, string? OrderStatus, decimal? TotalAmount);
