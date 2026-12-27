using Application.Abstractions.Authentication;
using Application.Exceptions;
using Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

public sealed class CustomerRegistration(UserManager<ApplicationUser> users,
    ShopContext context) : ICustomerRegistration
{
    public async Task<string> RegisterAsync(string email, string password, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var user = new ApplicationUser { UserName = email, Email = email };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new RequestException(400, string.Join(" ", result.Errors.Select(e => e.Description)));

        // Never trust a role supplied by the registration form.
        if (!(await users.AddToRoleAsync(user, Roles.Customer)).Succeeded)
            throw new RequestException(500, "Could not assign the customer role.");
        await transaction.CommitAsync(ct);
        return user.Id;
    }
}
