using FluentValidation;

namespace Application.Products;

public record ProductDto(int Id, string Name, string? Description, decimal Price);
public record ProductInput(string Name, string? Description, decimal Price);

public class ProductValidator : AbstractValidator<ProductInput>
{
    public ProductValidator()
    {
        RuleFor(p => p.Name).NotEmpty().MaximumLength(120);
        RuleFor(p => p.Description).MaximumLength(500);
        RuleFor(p => p.Price).GreaterThan(0).PrecisionScale(12, 2, true);
    }
}
