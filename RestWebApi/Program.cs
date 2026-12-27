using Application.Abstractions.Authentication;
using Application.Abstractions.Mail;
using Application.Abstractions.Persistence;
using Application.Orders.Commands;
using Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Authentication;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RestWebApi.Exceptions;
using RestWebApi.Workers;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var config = builder.Configuration;

services.AddControllers();
services.AddOpenApi();
services.AddProblemDetails();
services.AddExceptionHandler<GlobalExceptionHandler>();
services.AddDbContext<ShopContext>(o => o.UseSqlServer(config.GetConnectionString("Shop")));
services.AddScoped<IUnitOfWork, EfUnitOfWork>();
services.AddScoped<ICustomerRegistration, CustomerRegistration>();
services.AddValidatorsFromAssemblyContaining<CreateOrderValidator>();
services.AddMediatR(o => o.RegisterServicesFromAssemblyContaining<CreateOrderCommand>());

services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 8;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<ShopContext>();

var bytes = Encoding.UTF8.GetBytes(config["Jwt:Key"] ?? "");
if (bytes.Length < 32) throw new InvalidOperationException("Set Jwt:Key using user secrets (32+ bytes).");
var key = new SymmetricSecurityKey(bytes);
services.AddSingleton(key);
services.AddScoped<ITokenService, JwtTokenService>();
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = key,
        ValidateIssuer = true, ValidIssuer = "order-outbox",
        ValidateAudience = true, ValidAudience = "shop-client",
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(15),
        RoleClaimType = "role", NameClaimType = "sub"
    };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = context =>
        {
            if (string.IsNullOrWhiteSpace(context.Principal?.FindFirst("sub")?.Value) ||
                string.IsNullOrWhiteSpace(context.Principal?.FindFirst("email")?.Value))
                context.Fail("Missing account claims.");
            return Task.CompletedTask;
        }
    };
});
services.AddAuthorization();

var mail = new MailSettings(config.GetValue("Mail:Mode", DeliveryMode.Outbox),
    config.GetValue("Mail:Scenario", MailScenario.Success));
if (!Enum.IsDefined(mail.Mode) || !Enum.IsDefined(mail.Scenario))
    throw new InvalidOperationException("Unknown mail mode or scenario.");
services.AddSingleton(mail);
services.AddSingleton<IEmailService, FakeEmailService>();
if (mail.Mode == DeliveryMode.Outbox) services.AddHostedService<OutboxWorker>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var name in new[] { Roles.Customer, Roles.Admin })
        if (!await roles.RoleExistsAsync(name) && !(await roles.CreateAsync(new IdentityRole(name))).Succeeded)
            throw new InvalidOperationException("Role setup failed.");

    // Optional local admin. Never promote an existing customer.
    if (app.Environment.IsDevelopment() && config["Admin:Password"] is { Length: > 0 } password)
    {
        const string email = "admin@example.test";
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await users.FindByNameAsync(email);
        if (admin == null)
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopContext>();
            await using var tx = await db.Database.BeginTransactionAsync();
            admin = new ApplicationUser { Email = email, UserName = email };
            if (!(await users.CreateAsync(admin, password)).Succeeded ||
                !(await users.AddToRoleAsync(admin, Roles.Admin)).Succeeded)
                throw new InvalidOperationException("Admin setup failed. Check Identity password requirements.");
            await tx.CommitAsync();
        }
        else if (!await users.IsInRoleAsync(admin, Roles.Admin))
            throw new InvalidOperationException("Admin address belongs to a non-admin account.");
    }
}

app.Run();
