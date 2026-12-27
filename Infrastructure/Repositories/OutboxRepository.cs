using Application.Abstractions.Persistence;
using Application.Outbox.Queries;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class OutboxRepository(ShopContext db) : IOutboxRepository
{
    public Task<int> CountFailedAsync(CancellationToken ct) =>
        db.OutboxMessages.CountAsync(m =>
            m.SentAtUtc == null && m.Attempts > 0 && m.LastError != null, ct);

    public Task<OutboxMessage?> GetNextAsync(DateTime now, CancellationToken ct) =>
        db.OutboxMessages.Include(m => m.Order).ThenInclude(o => o.Items)
            .Where(m => m.SentAtUtc == null && m.NextAttemptUtc <= now)
            .OrderBy(m => m.NextAttemptUtc).ThenBy(m => m.Id).FirstOrDefaultAsync(ct);

    public Task<List<MessageDto>> GetAsync(int? orderId, CancellationToken ct)
    {
        var query = db.OutboxMessages.AsNoTracking();
        if (orderId.HasValue) query = query.Where(m => m.OrderId == orderId.Value);
        return query.OrderByDescending(m => m.CreatedAtUtc).Take(100)
            .Select(m => new MessageDto(m.Id, m.OrderId, m.Attempts, m.CreatedAtUtc,
                m.SentAtUtc, m.SentAtUtc == null ? m.NextAttemptUtc : null, m.LastError))
            .ToListAsync(ct);
    }
}
