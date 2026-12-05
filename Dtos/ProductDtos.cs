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


public record ProductV2Dto(
    ProductInfoV2Dto Product,
    PricingV2Dto Pricing,
    AvailabilityV2Dto Availability,
    MediaV2Dto Media,
    ProductMetaV2Dto Meta
);

public record ProductInfoV2Dto(
        int Id,
        string Name,
        string? Description,
        CategoryRefV2Dto Category
);

public record CategoryRefV2Dto(int Id, string Name);

public record PricingV2Dto(decimal Value, string Currency, string Formatted);

public record AvailabilityV2Dto(bool InStock, int Quantity, string Status);

public record MediaV2Dto(string? ImageUrl, bool HasImage);

public record ProductMetaV2Dto(DateTime CreatedAt);

public record ProductPageV2Dto(IReadOnlyList<ProductV2Dto> Items, PaginationV2Dto Pagination);

public record PaginationV2Dto(int Page, int PageSize, int TotalCount, int TotalPages, bool HasNext, bool HasPrevious);
