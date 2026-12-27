using Application.Abstractions.Persistence;
using MediatR;

namespace Application.Outbox.Queries;

public sealed record CountFailedOutboxMessagesQuery() : IRequest<int>;

public sealed class CountFailedOutboxMessagesQueryHandler(IUnitOfWork unit)
    : IRequestHandler<CountFailedOutboxMessagesQuery, int>
{
    public Task<int> Handle(CountFailedOutboxMessagesQuery request, CancellationToken ct)
        => unit.OutboxRepository.CountFailedAsync(ct);
}
