namespace Application.Abstractions.Mail;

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
