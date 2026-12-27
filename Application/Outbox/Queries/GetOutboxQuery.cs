using Application.Abstractions.Persistence;
using MediatR;

namespace Application.Outbox.Queries;

public record MessageDto(Guid Id, int OrderId, int Attempts, DateTime CreatedAtUtc,
    DateTime? SentAtUtc, DateTime? RetryAtUtc, string? LastError);
public record GetOutboxQuery(int? OrderId) : IRequest<List<MessageDto>>;

public class GetOutboxQueryHandler(IUnitOfWork unit)
    : IRequestHandler<GetOutboxQuery, List<MessageDto>>
{
    public Task<List<MessageDto>> Handle(GetOutboxQuery request, CancellationToken ct)
        => unit.OutboxRepository.GetAsync(request.OrderId, ct);
}
