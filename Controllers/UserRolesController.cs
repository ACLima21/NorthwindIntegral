using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Security;

namespace NorthwindWeb.Controllers;

/// <summary>
/// Asignación de roles. Solo un Administrador entra: el atributo usa la
/// constante de <see cref="RolesName"/>, no el nombre del rol como texto.
/// </summary>
[Authorize(Roles = RolesName.Administrador)]
public class UserRolesController : Controller
{
    private readonly UserManager<IdentityUser> _users;

    public UserRolesController(UserManager<IdentityUser> users)
    {
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var usuarios = await _users.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        // La clave es el Id del usuario para que la vista cruce el modelo
        // (lista de IdentityUser) con los roles de cada uno.
        var rolesDeUsuario = new Dictionary<string, IList<string>>();
        foreach (var usuario in usuarios)
            rolesDeUsuario[usuario.Id] = await _users.GetRolesAsync(usuario);

        ViewBag.RolesDeUsuario = rolesDeUsuario;
        ViewBag.TodosLosRoles = (IList<string>)RolesName.TodosLosRoles;
        return View(usuarios);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string userId)
    {
        var usuario = await _users.FindByIdAsync(userId);
        if (usuario is null)
            return NotFound();

        await CargarRolesParaEditar(usuario);
        return View(usuario);
    }

    // El formulario envía userId y roles (un valor por casilla marcada).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string userId, string[]? roles)
    {
        var usuario = await _users.FindByIdAsync(userId);
        if (usuario is null)
            return NotFound();

        // Se ignoran nombres que no estén en TodosLosRoles: el post no puede
        // inventar un rol que el seed no haya creado.
        var solicitados = (roles ?? [])
            .Where(rol => RolesName.TodosLosRoles.Contains(rol))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var actuales = await _users.GetRolesAsync(usuario);
        var quitaAdministrador = actuales.Contains(RolesName.Administrador)
            && !solicitados.Contains(RolesName.Administrador);

        if (quitaAdministrador)
        {
            // Aunque existan otros administradores: si se lo quita a sí mismo
            // puede perder el acceso a esta pantalla y no poder recuperarlo.
            if (usuario.Id == _users.GetUserId(User))
            {
                ModelState.AddModelError(string.Empty,
                    "No puedes quitarte a ti mismo el rol Administrador.");
            }

            var administradores =
                await _users.GetUsersInRoleAsync(RolesName.Administrador);
            if (administradores.Count <= 1)
            {
                ModelState.AddModelError(string.Empty,
                    "Debe quedar al menos un usuario con el rol Administrador.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarRolesParaEditar(usuario);
            return View(usuario);
        }

        var quitar = actuales
            .Except(solicitados, StringComparer.Ordinal)
            .ToList();
        var agregar = solicitados
            .Except(actuales, StringComparer.Ordinal)
            .ToList();

        foreach (var rol in quitar)
        {
            var resultado = await _users.RemoveFromRoleAsync(usuario, rol);
            if (!resultado.Succeeded)
                return await VistaConErrores(usuario, resultado);
        }

        foreach (var rol in agregar)
        {
            var resultado = await _users.AddToRoleAsync(usuario, rol);
            if (!resultado.Succeeded)
                return await VistaConErrores(usuario, resultado);
        }

        if (quitar.Count > 0 || agregar.Count > 0)
        {
            // La cookie sigue llevando los roles antiguos. Renovar el sello
            // hace que deje de coincidir con el de la base y el validador
            // rechace esa cookie en la siguiente revisión.
            var sello = await _users.UpdateSecurityStampAsync(usuario);
            if (!sello.Succeeded)
                return await VistaConErrores(usuario, sello);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRolesParaEditar(IdentityUser usuario)
    {
        ViewBag.RolesDeUsuario = await _users.GetRolesAsync(usuario);
        ViewBag.TodosLosRoles = (IList<string>)RolesName.TodosLosRoles;
    }

    private async Task<IActionResult> VistaConErrores(
        IdentityUser usuario, IdentityResult resultado)
    {
        foreach (var error in resultado.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        await CargarRolesParaEditar(usuario);
        return View(usuario);
    }
}
