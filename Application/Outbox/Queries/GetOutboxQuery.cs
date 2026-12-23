using Domain;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Outbox.Queries;

public record MessageDto(Guid Id, int OrderId, int Attempts, DateTime CreatedAtUtc,
    DateTime? SentAtUtc, DateTime? RetryAtUtc, string? LastError);
public record GetOutboxQuery(int? OrderId) : IRequest<List<MessageDto>>;

public class GetOutboxQueryHandler(IRepository<OutboxMessage> messages)
    : IRequestHandler<GetOutboxQuery, List<MessageDto>>
{
    public Task<List<MessageDto>> Handle(GetOutboxQuery request, CancellationToken ct)
    {
        var query = messages.Query().AsNoTracking();
        if (request.OrderId.HasValue) query = query.Where(m => m.OrderId == request.OrderId.Value);
        return query.OrderByDescending(m => m.CreatedAtUtc).Take(100)
            .Select(m => new MessageDto(m.Id, m.OrderId, m.Attempts, m.CreatedAtUtc,
                m.SentAtUtc, m.SentAtUtc == null ? m.NextAttemptUtc : null, m.LastError))
            .ToListAsync(ct);
    }
}
