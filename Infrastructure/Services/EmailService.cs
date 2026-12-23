using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public enum DeliveryMode { Direct, Outbox }
public enum MailScenario { Success, Slow, FailOnce, AlwaysFail, CrashAfterSend }
public record MailSettings(DeliveryMode Mode, MailScenario Scenario);
public record Receipt(Guid MessageId, int OrderId, string Recipient, decimal Total);
public class MailUnavailableException() : Exception("Simulated mail failure.") { }
public class LostAcknowledgementException() : Exception("Simulated failure after sending.") { }

public interface IEmailService
{
    Task SendAsync(Receipt receipt, CancellationToken ct);
}

public class FakeEmailService(MailSettings settings, ILogger<FakeEmailService> logger) : IEmailService
{
    private readonly ConcurrentDictionary<Guid, byte> firstAttempts = new();

    public async Task SendAsync(Receipt receipt, CancellationToken ct)
    {
        if (settings.Scenario == MailScenario.Slow)
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        if (settings.Scenario == MailScenario.AlwaysFail ||
            (settings.Scenario == MailScenario.FailOnce && firstAttempts.TryAdd(receipt.MessageId, 0)))
            throw new MailUnavailableException();

        // This log is the fake inbox. No recipient address or token is logged.
        logger.LogInformation("DELIVERED {MessageId}: Order #{OrderId} confirmed. Total: {Total} RSD",
            receipt.MessageId, receipt.OrderId, receipt.Total);
        if (settings.Scenario == MailScenario.CrashAfterSend && firstAttempts.TryAdd(receipt.MessageId, 0))
            throw new LostAcknowledgementException();
    }
}
