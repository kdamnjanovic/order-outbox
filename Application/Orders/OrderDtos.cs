using Domain;

namespace Application.Orders;

public record OrderItemInput(int ProductId, int Quantity);
public record OrderInput(List<OrderItemInput> Items);
public record OrderItemDto(int ProductId, int Quantity, decimal UnitPrice);
public record OrderDto(int Id, DateTime CreatedAtUtc, List<OrderItemDto> Items)
{
    public decimal Total => Items.Sum(i => i.Quantity * i.UnitPrice);

    public static OrderDto From(Order order) => new(order.Id, order.CreatedAtUtc,
        order.Items.OrderBy(i => i.ProductId)
            .Select(i => new OrderItemDto(i.ProductId, i.Quantity, i.UnitPrice)).ToList());
}
