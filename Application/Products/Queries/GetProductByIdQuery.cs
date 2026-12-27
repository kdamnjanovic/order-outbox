using Application.Abstractions.Persistence;
using Application.Exceptions;
using MediatR;

namespace Application.Products.Queries;

public record GetProductByIdQuery(int Id) : IRequest<ProductDto>;

public class GetProductByIdQueryHandler(IUnitOfWork unit)
    : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken ct)
        => await unit.ProductRepository.GetByIdAsync(request.Id, ct)
            ?? throw new RequestException(404, "Product not found.");
}
