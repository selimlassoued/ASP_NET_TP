using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data;

// Au démarrage : crée les rôles et le compte administrateur s'ils n'existent pas.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer })
        {
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        }

        // Le mot de passe vient des User Secrets ou de la variable d'environnement Admin__Password.
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("Admin:Email ou Admin:Password absent : compte administrateur non créé.");
            return;
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, City = "Tunis" };
            Check(await users.CreateAsync(admin, password));
        }

        if (!await users.IsInRoleAsync(admin, AppRoles.Admin))
            Check(await users.AddToRoleAsync(admin, AppRoles.Admin));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
