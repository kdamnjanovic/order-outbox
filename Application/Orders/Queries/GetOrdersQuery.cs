using Domain;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Orders.Queries;

public record GetOrdersQuery(string? OwnerId, int? Id = null) : IRequest<List<OrderDto>>;

public class GetOrdersQueryHandler(IRepository<Order> orders) : IRequestHandler<GetOrdersQuery, List<OrderDto>>
{
    public async Task<List<OrderDto>> Handle(GetOrdersQuery request, CancellationToken ct)
    {
        var query = orders.Query().AsNoTracking();
        if (request.OwnerId != null) query = query.Where(o => o.UserId == request.OwnerId);
        if (request.Id.HasValue) query = query.Where(o => o.Id == request.Id.Value);
        var rows = await query.Include(o => o.Items).OrderByDescending(o => o.Id).ToListAsync(ct);
        return rows.Select(OrderDto.From).ToList();
    }
}
