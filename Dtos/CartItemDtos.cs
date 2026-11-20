namespace WebApi.Dtos;

public record CartItemDto
{
    public int Id { get; init; }
    public int CartId { get; init; }
    public int Quantity { get; init; }
    public ProductShortDto Product { get; init; } = null!;
}

public record CreateCartItemDto(int CartId, int ProductId, int Quantity);

public record UpdateCartItemDto(int CartId, int ProductId, int Quantity);

public record PatchCartItemDto(int? CartId, int? ProductId, int? Quantity);
