using Application.Products;
using Domain;

namespace Application.Abstractions.Persistence;

public interface IProductRepository
{
    void Add(Product product);
    Task<Product?> FindActiveAsync(int id, CancellationToken ct);
    Task<List<ProductDto>> SearchAsync(string? name, CancellationToken ct);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<Dictionary<int, decimal>> GetActivePricesAsync(int[] ids, CancellationToken ct);
}
