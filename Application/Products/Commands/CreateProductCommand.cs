using Application.Abstractions.Persistence;
using Domain;
using FluentValidation;
using MediatR;

namespace Application.Products.Commands;

public record CreateProductCommand(ProductInput Input) : IRequest<int>;

public class CreateProductCommandHandler(IUnitOfWork unit,
    IValidator<ProductInput> validator) : IRequestHandler<CreateProductCommand, int>
{
    public async Task<int> Handle(CreateProductCommand request, CancellationToken ct)
    {
        var input = request.Input;
        await validator.ValidateAndThrowAsync(input, ct);
        var product = new Product { Name = input.Name.Trim(), Description = input.Description, Price = input.Price };
        unit.ProductRepository.Add(product);
        await unit.SaveChangesAsync(ct);
        return product.Id;
    }
}
