using Firmeza.Models;
using Firmeza.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var adminSection = configuration.GetSection("SeedAdmin");
        var enabled = adminSection.GetValue("Enabled", true);
        if (!enabled)
        {
            return;
        }

        var email = adminSection["Email"];
        var password = adminSection["Password"];
        var fullName = adminSection["FullName"] ?? "Administrador";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var adminUser = await userManager.FindByEmailAsync(email);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };

            var createResult = await userManager.CreateAsync(adminUser, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear el usuario administrador: {string.Join(", ", createResult.Errors.Select(x => x.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, RoleNames.Administrator))
        {
            var addRoleResult = await userManager.AddToRoleAsync(adminUser, RoleNames.Administrator);
            if (!addRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo asignar el rol administrador: {string.Join(", ", addRoleResult.Errors.Select(x => x.Description))}");
            }
        }

        await SeedProductsAsync(context);
        await SeedClientAccountsAsync(context, userManager);
    }

    private static async Task SeedProductsAsync(ApplicationDbContext context)
    {
        var samples = new[]
        {
            new Product
            {
                Sku = "SKU-001",
                Name = "Cemento Portland",
                Description = "Saco de cemento para obra general.",
                UnitPrice = 32000m,
                Stock = 100m,
                IsActive = true
            },
            new Product
            {
                Sku = "SKU-002",
                Name = "Arena Fina",
                Description = "Arena lavada para acabados y mezcla.",
                UnitPrice = 18000m,
                Stock = 150m,
                IsActive = true
            },
            new Product
            {
                Sku = "SKU-003",
                Name = "Varilla 3/8",
                Description = "Acero corrugado para refuerzo estructural.",
                UnitPrice = 125000m,
                Stock = 60m,
                IsActive = true
            }
        };

        foreach (var sample in samples)
        {
            var exists = await context.Products.AnyAsync(x => x.Sku == sample.Sku);
            if (!exists)
            {
                context.Products.Add(sample);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedClientAccountsAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        var samples = new[]
        {
            new ClientSeed
            {
                Email = "cliente1@firmeza.local",
                Password = "Cliente123!",
                FullName = "Maria Gomez",
                DocumentNumber = "900100001",
                BusinessName = "Ferreteria Central SAS",
                Phone = "3001000001",
                Address = "Calle 100 # 10-20"
            },
            new ClientSeed
            {
                Email = "cliente2@firmeza.local",
                Password = "Cliente123!",
                FullName = "Carlos Perez",
                DocumentNumber = "900100002",
                BusinessName = "Constructora Andes SAS",
                Phone = "3001000002",
                Address = "Carrera 20 # 40-15"
            },
            new ClientSeed
            {
                Email = "cliente3@firmeza.local",
                Password = "Cliente123!",
                FullName = "Laura Torres",
                DocumentNumber = "900100003",
                BusinessName = "Inversiones del Norte SAS",
                Phone = "3001000003",
                Address = "Avenida 50 # 12-34"
            }
        };

        foreach (var sample in samples)
        {
            var user = await userManager.FindByEmailAsync(sample.Email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = sample.Email,
                    Email = sample.Email,
                    EmailConfirmed = true,
                    FullName = sample.FullName
                };

                var createResult = await userManager.CreateAsync(user, sample.Password);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el cliente {sample.Email}: {string.Join(", ", createResult.Errors.Select(x => x.Description))}");
                }

                var addRoleResult = await userManager.AddToRoleAsync(user, RoleNames.Client);
                if (!addRoleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo asignar el rol de cliente a {sample.Email}: {string.Join(", ", addRoleResult.Errors.Select(x => x.Description))}");
                }
            }

            var customer = await context.Customers.SingleOrDefaultAsync(x => x.DocumentNumber == sample.DocumentNumber);
            if (customer is null)
            {
                context.Customers.Add(new Customer
                {
                    ApplicationUserId = user.Id,
                    DocumentNumber = sample.DocumentNumber,
                    BusinessName = sample.BusinessName,
                    ContactName = sample.FullName,
                    Email = sample.Email,
                    Phone = sample.Phone,
                    Address = sample.Address,
                    IsActive = true
                });
            }
        }

        await context.SaveChangesAsync();
    }

    private sealed class ClientSeed
    {
        public string Email { get; init; } = string.Empty;
        public string Password { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string DocumentNumber { get; init; } = string.Empty;
        public string BusinessName { get; init; } = string.Empty;
        public string? Phone { get; init; }
        public string? Address { get; init; }
    }
}
