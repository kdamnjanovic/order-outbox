namespace Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    IProductRepository ProductRepository { get; }
    IOrderRepository OrderRepository { get; }
    IOutboxRepository OutboxRepository { get; }
    Task<int> SaveChangesAsync(CancellationToken ct);
}
