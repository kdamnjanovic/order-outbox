using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Repositories;
using Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Orders.Commands;

public record CreateOrderCommand(string UserId, string Email, List<OrderItemInput> Items) : IRequest<OrderDto>;

public class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Items).Cascade(CascadeMode.Stop).NotEmpty()
            .Must(items => items.Count <= 100 && items.All(i => i != null))
            .WithMessage("Provide up to 100 valid lines.")
            .Must(items => items.Select(i => i.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Use one line per product.");
        RuleForEach(x => x.Items).NotNull().ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0);
            item.RuleFor(i => i.Quantity).InclusiveBetween(1, 1000);
        });
    }
}

public class CreateOrderCommandHandler(IRepository<Order> orders, IRepository<Product> products,
    IUnitOfWork unit, IValidator<CreateOrderCommand> validator, MailSettings settings, IEmailService mail)
    : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var ids = request.Items.Select(i => i.ProductId).ToArray();
        var prices = await products.Query().Where(p => p.IsActive && ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price, ct);
        if (prices.Count != ids.Length)
            throw new RequestException(400, "Unknown or inactive product.");

        // Only the server decides what a product costs.
        var order = new Order { UserId = request.UserId };
        foreach (var line in request.Items)
            order.Items.Add(new OrderItem
            {
                ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = prices[line.ProductId]
            });

        if (settings.Mode == DeliveryMode.Outbox)
            order.Confirmation = new OutboxMessage { Recipient = request.Email };

        // One tracked graph, one SQL transaction. Never send mail before the commit.
        orders.Add(order);
        await unit.SaveChangesAsync(ct);
        var result = OrderDto.From(order);
        if (settings.Mode == DeliveryMode.Direct)
        {
            try
            {
                await mail.SendAsync(new Receipt(Guid.NewGuid(), order.Id, request.Email, result.Total), ct);
            }
            catch (Exception ex) when (ex is MailUnavailableException or LostAcknowledgementException)
            {
                throw new RequestException(503, $"Order #{order.Id} was saved. Email is unconfirmed. Do not resubmit.");
            }
        }
        return result;
    }
}
