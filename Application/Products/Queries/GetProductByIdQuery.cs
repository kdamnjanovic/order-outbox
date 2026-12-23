using Application.Exceptions;
using Domain;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Products.Queries;

public record GetProductByIdQuery(int Id) : IRequest<ProductDto>;

public class GetProductByIdQueryHandler(IRepository<Product> products)
    : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken ct)
        => await products.Query().Where(p => p.Id == request.Id && p.IsActive)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price)).SingleOrDefaultAsync(ct)
            ?? throw new RequestException(404, "Product not found.");
}
