using Application.Abstractions.Persistence;
using Application.Orders;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class OrderRepository(ShopContext db) : IOrderRepository
{
    public void Add(Order order) => db.Orders.Add(order);

    public async Task<List<OrderDto>> GetAsync(string? ownerId, int? id, CancellationToken ct)
    {
        var query = db.Orders.AsNoTracking();
        if (ownerId != null) query = query.Where(o => o.UserId == ownerId);
        if (id.HasValue) query = query.Where(o => o.Id == id.Value);
        var rows = await query.Include(o => o.Items)
            .OrderByDescending(o => o.Id).ToListAsync(ct);
        return rows.Select(OrderDto.From).ToList();
    }
}
