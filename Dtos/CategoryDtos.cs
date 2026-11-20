namespace WebApi.Dtos;

public record CategoryDto
{
    public int Id { get; init; }
    public string NameCategory { get; init; } = null!;
    public string? DescriptionCategory { get; init; }
}

public record CreateCategoryDto(string NameCategory, string? DescriptionCategory);

public record UpdateCategoryDto(string NameCategory, string? DescriptionCategory);

public record PatchCategoryDto(string? NameCategory, string? DescriptionCategory);
