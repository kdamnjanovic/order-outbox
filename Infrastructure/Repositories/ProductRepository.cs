using Application.Abstractions.Persistence;
using Application.Products;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class ProductRepository(ShopContext db) : IProductRepository
{
    public void Add(Product product) => db.Products.Add(product);

    public Task<Product?> FindActiveAsync(int id, CancellationToken ct) =>
        db.Products.SingleOrDefaultAsync(p => p.Id == id && p.IsActive, ct);

    public Task<Dictionary<int, decimal>> GetActivePricesAsync(int[] ids, CancellationToken ct) =>
        db.Products.AsNoTracking().Where(p => p.IsActive && ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price, ct);

    public Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Products.AsNoTracking().Where(p => p.Id == id && p.IsActive)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price))
            .SingleOrDefaultAsync(ct);

    public Task<List<ProductDto>> SearchAsync(string? name, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking().Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(name))
            query = query.Where(p => p.Name.Contains(name));
        return query.OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price))
            .ToListAsync(ct);
    }
}
