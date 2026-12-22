namespace NorthwindWeb.Security;

/// <summary>
/// Nombres de rol como constantes, para no repetir cadenas sueltas
/// y poder renombrar un rol en un solo lugar.
/// </summary>
public static class RolesName
{
    public const string Administrador = "Administrador";
    public const string Vendedor = "Vendedor";
    public const string Cliente = "Cliente";
    public const string Consulta = "Consulta";

    // Compuestas: para [Authorize(Roles = ...)], que admite varios separados por coma.
    public const string AdministradorOVendedor = Administrador + "," + Vendedor;
    public const string Todos = Administrador + "," + Vendedor + "," + Cliente + "," + Consulta;

    // Para el seed de Identity.
    public static readonly string[] TodosLosRoles =
    {
        Administrador, Vendedor, Cliente, Consulta
    };
}