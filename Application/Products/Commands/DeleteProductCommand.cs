using Application.Exceptions;
using Domain;
using Infrastructure;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Products.Commands;

public record DeleteProductCommand(int Id) : IRequest;

public class DeleteProductCommandHandler(IRepository<Product> products, IUnitOfWork unit)
    : IRequestHandler<DeleteProductCommand>
{
    public async Task Handle(DeleteProductCommand request, CancellationToken ct)
    {
        var product = await products.Query().SingleOrDefaultAsync(p => p.Id == request.Id && p.IsActive, ct)
            ?? throw new RequestException(404, "Product not found.");
        // Keep references from existing orders intact.
        product.IsActive = false;
        await unit.SaveChangesAsync(ct);
    }
}
