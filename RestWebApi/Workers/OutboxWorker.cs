using Infrastructure;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace RestWebApi.Workers;

public class OutboxWorker(IServiceScopeFactory scopes, IEmailService mail,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await ProcessNextAsync(stoppingToken)) continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox polling failed.");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken ct)
    {
        // Each attempt gets a fresh context. This demo assumes a single worker.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopContext>();
        var now = DateTime.UtcNow;
        var message = await db.OutboxMessages.Include(m => m.Order).ThenInclude(o => o.Items)
            .Where(m => m.SentAtUtc == null && m.NextAttemptUtc <= now)
            .OrderBy(m => m.NextAttemptUtc).ThenBy(m => m.Id).FirstOrDefaultAsync(ct);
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
        await db.SaveChangesAsync(ct);
        return true;
    }
}
