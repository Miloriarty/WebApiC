using System.Globalization;
using WebApi.Dtos;

namespace WebApi.Mapping;

// Преобразует плоский ProductDto (контракт 1.0) в вложенную структуру контракта 2.0.
// Сервис и база не меняются: версия 2.0 — это другое представление тех же данных.
public static class ProductV2Mapper
{
    private const string Currency = "RUB";

    // Остаток, начиная с которого товар считается «заканчивающимся»
    private const int LowStockThreshold = 5;

    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public static ProductV2Dto ToV2(this ProductDto p) => new(
        Product: new ProductInfoV2Dto(
            p.Id,
            p.NameProduct,
            p.DescriptionProduct,
            new CategoryRefV2Dto(p.Category.Id, p.Category.NameCategory)),
        Pricing: new PricingV2Dto(
            p.Price,
            Currency,
            // "85 000,00 ₽" — готовая строка для отображения
            p.Price.ToString("N2", Russian) + " ₽"),
        Availability: new AvailabilityV2Dto(
            InStock: p.Stock > 0,
            Quantity: p.Stock,
            Status: p.Stock switch
            {
                <= 0 => "OutOfStock",
                <= LowStockThreshold => "LowStock",
                _ => "InStock"
            }),
        Media: new MediaV2Dto(p.ImagePath, !string.IsNullOrWhiteSpace(p.ImagePath)),
        Meta: new ProductMetaV2Dto(p.CreatedAt));

    public static ProductPageV2Dto ToV2Page(this IEnumerable<ProductDto> items, int page, int pageSize, int totalCount)
    {
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new ProductPageV2Dto(
            items.Select(ToV2).ToList(),
            new PaginationV2Dto(page, pageSize, totalCount, totalPages,
                HasNext: page < totalPages,
                HasPrevious: page > 1));
    }
}
