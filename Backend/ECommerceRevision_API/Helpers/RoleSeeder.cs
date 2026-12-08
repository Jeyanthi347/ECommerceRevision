
using Microsoft.AspNetCore.Identity;

namespace ECommerceRevision_API.Helpers;

public static class RoleSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles = { "Admin", "Customer" };

        foreach (var role in roles)
        {
            bool roleExists = await roleManager.RoleExistsAsync(role);

            if (!roleExists)
            {
                var identityRole = new IdentityRole(role);

                await roleManager.CreateAsync(identityRole);
            }
        }
    }
}
