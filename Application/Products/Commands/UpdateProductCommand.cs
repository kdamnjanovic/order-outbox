using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Products.Commands;

public record UpdateProductCommand(int Id, ProductInput Input) : IRequest;

public class UpdateProductCommandHandler(IRepository<Product> products, IUnitOfWork unit,
    IValidator<ProductInput> validator) : IRequestHandler<UpdateProductCommand>
{
    public async Task Handle(UpdateProductCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request.Input, ct);
        var product = await products.Query().SingleOrDefaultAsync(p => p.Id == request.Id && p.IsActive, ct)
            ?? throw new RequestException(404, "Product not found.");
        product.Name = request.Input.Name.Trim();
        product.Description = request.Input.Description;
        product.Price = request.Input.Price;
        await unit.SaveChangesAsync(ct);
    }
}
