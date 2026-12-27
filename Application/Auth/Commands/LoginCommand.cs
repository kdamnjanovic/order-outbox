using Application.Abstractions.Authentication;
using Application.Exceptions;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<string>;

public class LoginCommandHandler(UserManager<ApplicationUser> users, ITokenService jwt)
    : IRequestHandler<LoginCommand, string>
{
    public async Task<string> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await users.FindByNameAsync(request.Email);
        if (user == null || !await users.CheckPasswordAsync(user, request.Password))
            throw new RequestException(401, "Invalid email or password.");
        return jwt.GenerateToken(user, await users.GetRolesAsync(user));
    }
}
