using Application.Abstractions.Authentication;
using FluentValidation;
using MediatR;

namespace Application.Auth.Commands;

public record RegisterCommand(string Email, string Password) : IRequest<string>;

public class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}

public class RegisterCommandHandler(ICustomerRegistration registration,
    IValidator<RegisterCommand> validator) : IRequestHandler<RegisterCommand, string>
{
    public async Task<string> Handle(RegisterCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await registration.RegisterAsync(request.Email, request.Password, ct);
    }
}
