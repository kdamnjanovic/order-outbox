using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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

public class RegisterCommandHandler(UserManager<ApplicationUser> users, ShopContext context,
    IValidator<RegisterCommand> validator) : IRequestHandler<RegisterCommand, string>
{
    public async Task<string> Handle(RegisterCommand request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new RequestException(400, string.Join(" ", result.Errors.Select(e => e.Description)));

        // Never trust a role supplied by the registration form.
        if (!(await users.AddToRoleAsync(user, Roles.Customer)).Succeeded)
            throw new RequestException(500, "Could not assign the customer role.");
        await transaction.CommitAsync(ct);
        return user.Id;
    }
}
