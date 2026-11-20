namespace WebApi.Dtos;

public record OrderItemDto
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int Quantity { get; init; }
    public decimal Price { get; init; }
    public ProductShortDto Product { get; init; } = null!;
}

public record CreateOrderItemDto(int OrderId, int ProductId, int Quantity, decimal Price);

public record UpdateOrderItemDto(int OrderId, int ProductId, int Quantity, decimal Price);

public record PatchOrderItemDto(int? OrderId, int? ProductId, int? Quantity, decimal? Price);
