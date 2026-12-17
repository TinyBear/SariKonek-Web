using Microsoft.AspNetCore.Identity;

namespace SariKonek.Web.Data;

public static class IdentityRoleSeeder
{
    private static readonly string[] RequiredRoles =
    {
        "Customer",
        "StoreOwner"
    };

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager =
            serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var roleName in RequiredRoles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole<Guid>(roleName));

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Unable to seed the '{roleName}' role: {errors}");
            }
        }
    }
}