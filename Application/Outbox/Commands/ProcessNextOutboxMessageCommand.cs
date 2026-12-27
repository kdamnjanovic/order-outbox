using Application.Abstractions.Mail;
using Application.Abstractions.Persistence;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Outbox.Commands;

public sealed record ProcessNextOutboxMessageCommand() : IRequest<bool>;

public sealed class ProcessNextOutboxMessageCommandHandler(IUnitOfWork unit,
    IEmailService mail, ILogger<ProcessNextOutboxMessageCommandHandler> logger)
    : IRequestHandler<ProcessNextOutboxMessageCommand, bool>
{
    public async Task<bool> Handle(ProcessNextOutboxMessageCommand request, CancellationToken ct)
    {
        var message = await unit.OutboxRepository.GetNextAsync(DateTime.UtcNow, ct);
        if (message == null) return false;

        message.Attempts++;
        try
        {
            var total = message.Order.Items.Sum(i => i.UnitPrice * i.Quantity);
            await mail.SendAsync(new Receipt(message.Id, message.OrderId, message.Recipient, total), ct);
            // A crash between SendAsync and this commit can cause a duplicate.
            message.SentAtUtc = DateTime.UtcNow;
            message.LastError = null;
        }
        catch (Exception ex) when (ex is MailUnavailableException or LostAcknowledgementException)
        {
            message.LastError = ex.Message;
            message.NextAttemptUtc = DateTime.UtcNow.AddSeconds(10);
            logger.LogWarning("Retry scheduled for {MessageId}: {Reason}", message.Id, ex.Message);
        }
        await unit.SaveChangesAsync(ct);
        return true;
    }
}
