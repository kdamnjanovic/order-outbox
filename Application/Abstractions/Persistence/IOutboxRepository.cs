using Application.Outbox.Queries;
using Domain;

namespace Application.Abstractions.Persistence;

public interface IOutboxRepository
{
    Task<List<MessageDto>> GetAsync(int? orderId, CancellationToken ct);
    Task<int> CountFailedAsync(CancellationToken ct);
    Task<OutboxMessage?> GetNextAsync(DateTime now, CancellationToken ct);
}
