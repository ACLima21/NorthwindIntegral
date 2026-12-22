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

        // Administrador inicial: correo y contraseña en user-secrets (BootstrapAdmin).
        await EnsureUserInRoleAsync(
            users,
            settings["BootstrapAdmin:Email"],
            settings["BootstrapAdmin:Password"],
            RolesName.Administrador);

        // Un usuario de laboratorio por cada rol restante. Misma forma de
        // configuración: DemoVendedor, DemoCliente y DemoConsulta, cada uno
        // con Email y Password. No van en el repositorio.
        await EnsureUserInRoleAsync(
            users,
            settings["DemoVendedor:Email"],
            settings["DemoVendedor:Password"],
            RolesName.Vendedor);
        await EnsureUserInRoleAsync(
            users,
            settings["DemoCliente:Email"],
            settings["DemoCliente:Password"],
            RolesName.Cliente);
        await EnsureUserInRoleAsync(
            users,
            settings["DemoConsulta:Email"],
            settings["DemoConsulta:Password"],
            RolesName.Consulta);
    }

    /// <summary>
    /// Crea el usuario si no existe y, si ya existe, solo le asegura el rol.
    /// Sin correo en configuración no hace nada, para que Development arranque
    /// aunque ese usuario de prueba no esté definido.
    /// </summary>
    private static async Task EnsureUserInRoleAsync(
        UserManager<IdentityUser> users,
        string? email,
        string? password,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(password))
                return;

            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                // RequireConfirmedAccount está activo y en local no hay bandeja.
                EmailConfirmed = true
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new Exception(string.Join("; ",
                    created.Errors.Select(e => e.Description)));
        }

        // No se reescribe la contraseña de un usuario que ya estaba creado.
        if (!await users.IsInRoleAsync(user, role))
        {
            var added = await users.AddToRoleAsync(user, role);
            if (!added.Succeeded)
                throw new Exception(string.Join("; ",
                    added.Errors.Select(e => e.Description)));
        }
    }
}
