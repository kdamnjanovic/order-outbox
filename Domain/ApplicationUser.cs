using Microsoft.AspNetCore.Identity;

namespace Domain;

public class ApplicationUser : IdentityUser
{
    public List<Order> Orders { get; set; } = [];
}

public static class Roles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
}
