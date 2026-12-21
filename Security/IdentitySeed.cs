using Microsoft.AspNetCore.Identity;

namespace NorthwindWeb.Security;

public static class IdentitySeed
{
    public static async Task RunAsync(
        IServiceProvider provider, IConfiguration settings)
    {
        using var scope = provider.CreateScope();
        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        foreach (var name in RolesName.TodosLosRoles)
        {
            if (!await roles.RoleExistsAsync(name))
            {
                var r = await roles.CreateAsync(new IdentityRole(name));
                if (!r.Succeeded)
                    throw new Exception(string.Join("; ",
                        r.Errors.Select(e => e.Description)));
            }
        }

        var email = settings["BootstrapAdmin:Email"];
        var password = settings["BootstrapAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(email) &&
            !string.IsNullOrWhiteSpace(password))
        {
            var admin = await users.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new IdentityUser {
                    UserName = email, Email = email,
                    EmailConfirmed = true // Solo laboratorio local
                };
                var created = await users.CreateAsync(admin, password);
                if (!created.Succeeded)
                    throw new Exception(string.Join("; ",
                        created.Errors.Select(e => e.Description)));
            }
            if (!await users.IsInRoleAsync(admin, RolesName.Administrador))
                await users.AddToRoleAsync(admin, RolesName.Administrador);
        }

        var sellerEmail = settings["DemoSeller:Email"];
        if (!string.IsNullOrWhiteSpace(sellerEmail))
        {
            var seller = await users.FindByEmailAsync(sellerEmail);
            if (seller != null &&
                !await users.IsInRoleAsync(seller, RolesName.Vendedor))
                await users.AddToRoleAsync(seller, RolesName.Vendedor);
        }
    }
}