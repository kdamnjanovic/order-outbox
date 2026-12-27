using Application.Orders;
using Domain;

namespace Application.Abstractions.Persistence;

public interface IOrderRepository
{
    void Add(Order order);
    Task<List<OrderDto>> GetAsync(string? ownerId, int? id, CancellationToken ct);
}
