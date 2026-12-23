namespace Application.Exceptions;

public class RequestException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
