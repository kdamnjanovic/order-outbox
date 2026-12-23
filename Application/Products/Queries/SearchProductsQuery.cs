using Domain;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Products.Queries;

public record SearchProductsQuery(string? Name) : IRequest<List<ProductDto>>;

public class SearchProductsQueryHandler(IRepository<Product> products)
    : IRequestHandler<SearchProductsQuery, List<ProductDto>>
{
    public async Task<List<ProductDto>> Handle(SearchProductsQuery request, CancellationToken ct)
    {
        var query = products.Query().AsNoTracking().Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(p => p.Name.Contains(request.Name));
        return await query.OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price)).ToListAsync(ct);
    }
}
