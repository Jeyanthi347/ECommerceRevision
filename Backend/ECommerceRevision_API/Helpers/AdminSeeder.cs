
using ECommerceRevision_API.Models;

using Microsoft.AspNetCore.Identity;

namespace ECommerceRevision_API.Helpers;

public static class AdminSeeder
{
    public static async Task SeedAdminAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<User>>();

        var adminSettings = configuration.GetSection("AdminUser");

        var email = adminSettings["Email"];
        var fullName = adminSettings["FullName"];
        var password = adminSettings["Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Admin credentials are missing from User Secrets.");
        }

        // Check whether the Admin account already exists
        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new User
            {
                FullName = fullName,
                Email = email,
                UserName = email,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Identity automatically hashes the password
            var createResult = await userManager.CreateAsync(
                admin,
                password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    createResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Admin creation failed: {errors}");
            }
        }

        // Ensure the account has the Admin role
        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin,
                "Admin");

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    roleResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Admin role assignment failed: {errors}");
            }
        }
    }
}
