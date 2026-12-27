using Application.Outbox.Commands;
using Application.Outbox.Queries;
using MediatR;

namespace RestWebApi.Workers;

public sealed class OutboxWorker(IServiceScopeFactory scopes,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(MonitorFailuresAsync(stoppingToken), DeliverAsync(stoppingToken));

    private async Task MonitorFailuresAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            do
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    int failed = await sender.Send(new CountFailedOutboxMessagesQuery(), ct);
                    logger.LogInformation("Outbox currently failed: {FailedCount}", failed);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not count failed Outbox messages.");
                }
            }
            while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task DeliverAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                if (await sender.Send(new ProcessNextOutboxMessageCommand(), ct))
                    continue;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox polling failed.");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }
}
