using Application.Abstractions.Persistence;
using Infrastructure.Repositories;

namespace Infrastructure.Persistence;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ShopContext context;

    public EfUnitOfWork(ShopContext context)
    {
        this.context = context;
        ProductRepository = new ProductRepository(context);
        OrderRepository = new OrderRepository(context);
        OutboxRepository = new OutboxRepository(context);
    }

    public IProductRepository ProductRepository { get; }
    public IOrderRepository OrderRepository { get; }
    public IOutboxRepository OutboxRepository { get; }
    public Task<int> SaveChangesAsync(CancellationToken ct) =>
        context.SaveChangesAsync(ct);
}
