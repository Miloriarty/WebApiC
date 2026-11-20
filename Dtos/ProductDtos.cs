namespace WebApi.Dtos;

public record ProductDto
{
    public int Id { get; init; }
    public string NameProduct { get; init; } = null!;
    public string? DescriptionProduct { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? ImagePath { get; init; }
    public CategoryDto Category { get; init; } = null!;
}

public record ProductShortDto
{
    public int Id { get; init; }
    public string NameProduct { get; init; } = null!;
    public decimal Price { get; init; }
    public int Stock { get; init; }
}

public record CreateProductDto(
    string NameProduct,
    string? DescriptionProduct,
    decimal Price,
    int Stock,
    int CategoryId,
    string? ImagePath);

public record UpdateProductDto(
    string NameProduct,
    string? DescriptionProduct,
    decimal Price,
    int Stock,
    int CategoryId,
    string? ImagePath);

public record PatchProductDto(
    string? NameProduct,
    string? DescriptionProduct,
    decimal? Price,
    int? Stock,
    int? CategoryId,
    string? ImagePath);
