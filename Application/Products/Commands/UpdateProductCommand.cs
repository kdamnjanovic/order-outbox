using Application.Abstractions.Persistence;
using Application.Exceptions;
using FluentValidation;
using MediatR;

namespace Application.Products.Commands;

public record UpdateProductCommand(int Id, ProductInput Input) : IRequest;

public class UpdateProductCommandHandler(IUnitOfWork unit,
    IValidator<ProductInput> validator) : IRequestHandler<UpdateProductCommand>
{
    public async Task Handle(UpdateProductCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request.Input, ct);
        var product = await unit.ProductRepository.FindActiveAsync(request.Id, ct)
            ?? throw new RequestException(404, "Product not found.");
        product.Name = request.Input.Name.Trim();
        product.Description = request.Input.Description;
        product.Price = request.Input.Price;
        await unit.SaveChangesAsync(ct);
    }
}
