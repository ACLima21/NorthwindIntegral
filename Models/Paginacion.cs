using Microsoft.AspNetCore.Mvc;

namespace NorthwindWeb.Models;

/// <summary>
/// Paginación de servidor: el tamaño es fijo para cumplir el laboratorio
/// (cinco registros por página) en todos los módulos.
/// </summary>
public static class Paginacion
{
    public const int TamanoPagina = 5;

    public static int TotalPaginas(int totalRegistros)
    {
        if (totalRegistros <= 0)
        {
            return 1;
        }

        return (int)Math.Ceiling(totalRegistros / (double)TamanoPagina);
    }

    public static int NormalizarPagina(int pagina, int totalRegistros)
    {
        var totalPaginas = TotalPaginas(totalRegistros);
        if (pagina < 1)
        {
            return 1;
        }

        if (pagina > totalPaginas)
        {
            return totalPaginas;
        }

        return pagina;
    }

    public static void Publicar(Controller controlador, int pagina, int totalRegistros)
    {
        controlador.ViewBag.Pagina = pagina;
        controlador.ViewBag.TotalRegistros = totalRegistros;
        controlador.ViewBag.TotalPaginas = TotalPaginas(totalRegistros);
        controlador.ViewBag.TamanoPagina = TamanoPagina;
    }
}
