using Application.Abstractions.Persistence;
using MediatR;

namespace Application.Products.Queries;

public record SearchProductsQuery(string? Name) : IRequest<List<ProductDto>>;

public class SearchProductsQueryHandler(IUnitOfWork unit)
    : IRequestHandler<SearchProductsQuery, List<ProductDto>>
{
    public Task<List<ProductDto>> Handle(SearchProductsQuery request, CancellationToken ct)
        => unit.ProductRepository.SearchAsync(request.Name, ct);
}
