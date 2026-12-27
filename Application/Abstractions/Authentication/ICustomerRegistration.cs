namespace Application.Abstractions.Authentication;

public interface ICustomerRegistration
{
    Task<string> RegisterAsync(string email, string password, CancellationToken ct);
}
