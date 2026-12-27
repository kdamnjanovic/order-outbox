using Application.Abstractions.Persistence;
using Application.Exceptions;
using MediatR;

namespace Application.Products.Commands;

public record DeleteProductCommand(int Id) : IRequest;

public class DeleteProductCommandHandler(IUnitOfWork unit)
    : IRequestHandler<DeleteProductCommand>
{
    public async Task Handle(DeleteProductCommand request, CancellationToken ct)
    {
        var product = await unit.ProductRepository.FindActiveAsync(request.Id, ct)
            ?? throw new RequestException(404, "Product not found.");
        // Keep references from existing orders intact.
        product.IsActive = false;
        await unit.SaveChangesAsync(ct);
    }
}
