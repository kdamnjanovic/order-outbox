using Application.Abstractions.Persistence;
using MediatR;

namespace Application.Orders.Queries;

public record GetOrdersQuery(string? OwnerId, int? Id = null) : IRequest<List<OrderDto>>;

public class GetOrdersQueryHandler(IUnitOfWork unit) : IRequestHandler<GetOrdersQuery, List<OrderDto>>
{
    public Task<List<OrderDto>> Handle(GetOrdersQuery request, CancellationToken ct)
        => unit.OrderRepository.GetAsync(request.OwnerId, request.Id, ct);
}
