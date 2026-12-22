# Entrega técnica — Northwind Integral

Documento para que otro modelo redacte el informe académico. Los números salen de la base local el 22 de diciembre de 2026. No hay capturas. No hay contraseñas.

La reflexión personal del estudiante (qué le costó, qué mejoraría con sus palabras) está marcada como pendiente. Aquí solo hay hechos del código y de las pruebas.

## 8.1 Información general

| Dato | Valor |
| --- | --- |
| Proyecto | Northwind Integral / ensamblado `NorthwindWeb` |
| Repositorio | https://github.com/ACLima21/NorthwindIntegral |
| Carpeta local | `/home/ACLima21/GitHub/ProyectoEnClaseNorthwind/NorthwindIntegral` |
| Rama | `master`, seguimiento de `origin/master` |
| Archivo de proyecto | `NorthwindWeb.csproj` |
| Framework | ASP.NET Core MVC + Razor Pages (Identity) |
| Plataforma | `net10.0` |
| SDK usado para compilar | 10.0.115 |
| Motor | PostgreSQL 17.12 (contenedor `postgres-db`, imagen `postgres:17`) |
| UI | Bootstrap 5.3.3, jQuery Validation y unobtrusive |

Paquetes directos de `NorthwindWeb.csproj`:

| Paquete | Versión |
| --- | --- |
| MailKit | 5.0.0 |
| Microsoft.AspNetCore.Authentication.Google | 10.0.0 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.3 |
| Microsoft.AspNetCore.Identity.UI | 10.0.3 |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 |
| Microsoft.EntityFrameworkCore.Tools | 10.0.15 |
| Microsoft.VisualStudio.Web.CodeGeneration.Design | 10.0.3 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |

EF Core transitivo: 10.0.15. Npgsql: 10.0.3.

Arquitectura: un solo proyecto web. Controladores MVC para el negocio. Razor Pages en `Areas/Identity` para la cuenta. Dos `DbContext` sobre la misma base `northwind`: `NorthwindContext` (tablas Northwind) y `ApplicationIdentityContext` (tablas `AspNet*`). Los secretos entran por `dotnet user-secrets` (`UserSecretsId` `60909c55-5204-47be-b5f4-b39cd57c2cf7`). `appsettings.json` solo tiene logging y `AllowedHosts`.

## 8.2 Base de datos

Tablas presentes y filas vivas (`pg_stat_user_tables` en el momento de la auditoría):

| Tabla | Filas | Entidad / uso |
| --- | --- | --- |
| categories | 8 | `Category`. Sin controlador propio. Lista desplegable de productos. |
| customers | 91 | `Customer`. Módulo Clientes. |
| employees | 9 | `Employee`. Módulo Empleados. |
| employee_territories | 49 | Relación muchos a muchos empleado–territorio. Sin pantalla. |
| order_details | 2155 | `OrderDetail`. Sin CRUD propio. Entra en los indicadores de unidades e importe. |
| orders | 830 | `Order`. Módulo Pedidos. |
| products | 77 | `Product`. Módulo Productos. |
| region | 4 | `Region`. Sin pantalla. |
| shippers | 6 | `Shipper`. Lista de transportistas del pedido. |
| suppliers | 29 | `Supplier`. Lista de proveedores del producto. |
| territories | 53 | `Territory`. Sin pantalla. |
| us_states | 51 | `UsState`. Sin pantalla. |
| AspNetUsers | 4 | Identity. |
| AspNetRoles | 4 | Administrador, Vendedor, Cliente, Consulta. |
| AspNetUserRoles | 4 | Un rol por usuario de laboratorio. |

Claves primarias mapeadas en `Data/NorthwindContext.cs`: `category_id`, `customer_id` (char 5), `employee_id`, `order_id`, (`order_id`,`product_id`), `product_id`, `region_id`, `shipper_id`, `supplier_id`, `territory_id`, `state_id`.

Claves foráneas reales de PostgreSQL (ninguna Northwind tiene `ON DELETE CASCADE`; Identity sí):

| Restricción | Desde | Hacia |
| --- | --- | --- |
| fk_products_categories | products.category_id | categories |
| fk_products_suppliers | products.supplier_id | suppliers |
| fk_orders_customers | orders.customer_id | customers |
| fk_orders_employees | orders.employee_id | employees |
| fk_orders_shippers | orders.ship_via | shippers |
| fk_order_details_orders | order_details.order_id | orders |
| fk_order_details_products | order_details.product_id | products |
| fk_employees_employees | employees.reports_to | employees |
| fk_employee_territories_employees | employee_territories | employees |
| fk_employee_territories_territories | employee_territories | territories |
| fk_territories_region | territories.region_id | region |

`NorthwindContext` declara esas navegaciones. Ejemplo de producto:

```282:288:Data/NorthwindContext.cs
entity.HasOne(d => d.Category).WithMany(p => p.Products)
    .HasForeignKey(d => d.CategoryId)
    .HasConstraintName("fk_products_categories");

entity.HasOne(d => d.Supplier).WithMany(p => p.Products)
    .HasForeignKey(d => d.SupplierId)
    .HasConstraintName("fk_products_suppliers");
```

Pedido hacia cliente, empleado y transportista: `fk_orders_customers`, `fk_orders_employees`, `fk_orders_shippers` en el mismo archivo, líneas 213-223.

Conexión: `ConnectionStrings:NorthwindConnection` y `ConnectionStrings:NorthwindIdentity` en user-secrets. Host local, puerto 5432, base `northwind`, usuario `postgres`. El valor de la contraseña no se copia aquí.

Registro en `Program.cs`:

```19:29:Program.cs
// Database First: DbContext generado desde Northwind
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("NorthwindConnection")
    )
);

builder.Services.AddDbContext<ApplicationIdentityContext>(options =>
    options.UseNpgsql(builder.Configuration
        .GetConnectionString("NorthwindIdentity")));
```

Database First en este repositorio: las entidades y `OnModelCreating` usan los nombres físicos (`ToTable("products")`, `HasColumnName("product_name")`, `HasMaxLength` igual al `varchar` de PostgreSQL). El comentario del código lo llama contexto generado desde Northwind. Identity se añadió con el generador: el `using` de `Program.cs` cita `dotnet aspnet-codegenerator identity --useDefaultUI`.

`__EFMigrationsHistory` tiene dos filas, ambas con producto EF 10.0.15:

- `20261127123203_InitialCreate`
- `20261204133615_InicioIdentity`

Eso significa que, en esta base, EF ya registró esas migraciones. `InitialCreate` crea las tablas Northwind vacías. Los 91 clientes y 830 pedidos son el conjunto clásico de Northwind, así que los datos se cargaron aparte o la base ya los tenía cuando se insertó el historial. El repositorio no incluye un `.sql` de restauración. No se ejecutó `database update` ni ningún `DROP` en esta sesión.

Herramientas: `dotnet ef` (paquete Tools 10.0.15) y `aspnet-codegenerator` (paquete Design 10.0.3). Comando de Identity citado en el fuente. No hay en el repositorio el comando exacto de `dotnet ef dbcontext scaffold` que produjo los modelos; el mapeo es el que deja ese flujo.

## 8.3 Módulos

### Inicio

- Controlador: `HomeController.Index`.
- Vistas: `Views/Home/Index.cshtml`, `Privacy.cshtml`.
- No es CRUD. Muestra cuatro conteos y los productos con stock menor o igual al punto de reorden.
- Estado: verificado por HTTP 200 el 22 de diciembre de 2026. Clientes 91, pedidos 830, productos 77, empleados 9, stock en punto de reorden 22.

### Clientes

- Controlador: `CustomersController`. Entidad: `Customer`. Clave: `CustomerId`.
- Vistas: Index, Details, Create, Edit, Delete.
- CRUD: las cinco acciones existen. Crear, editar y borrar no exigen rol (así estaba). 
- Validación: código obligatorio de 5 caracteres, compañía obligatoria de hasta 40, longitudes del esquema en el resto.
- Relaciones: un cliente tiene pedidos. Borrar `ALFKI` no elimina pedidos.
- Paginación: 91 registros, 19 páginas, 5 por página, orden `CompanyName`, `CustomerId`.
- Estado: verificado (listado, alta, baja y rechazo por clave foránea).

### Pedidos

- Controlador: `OrdersController`. Entidad: `Order`.
- Vistas: Index, Details, Create, Edit, Delete. `IndexTest` sigue siendo un ejercicio y todavía materializa todos los pedidos si se abre esa acción.
- CRUD: completo en `Index` y acciones estándar. Crear llama a `IOrderNotificationService` después de guardar. El servicio no estaba registrado en DI; ahora sí (`AddTransient` en `Program.cs`).
- Relaciones en el formulario: cliente (`CompanyName`), empleado (`LastName`), transportista (`CompanyName`).
- Validación: flete entre 0 y 99999999; fecha requerida y fecha de envío no anteriores a la fecha del pedido.
- Paginación: 830 pedidos, 166 páginas, orden `OrderDate` descendente y `OrderId` descendente.
- Estado del listado, la paginación y la validación: verificado. El envío SMTP real no se volvió a probar, para no mandar un correo.

### Productos

- Controlador: `ProductsController`. Entidad: `Product`.
- Vistas: Index, Details, Create, Edit, Delete. `IndexTest` conserva ejercicios de LINQ comentados y uno activo.
- Autorización previa, sin cambios: crear y editar exigen Administrador o Vendedor; borrar exige Administrador. El anónimo que pide `/Products/Create` recibe 302 a `/Identity/Account/Login?ReturnUrl=%2FProducts%2FCreate`.
- Relaciones: categoría y proveedor. En Edit, las listas muestran el nombre, no el id.
- Paginación: 77 productos, 16 páginas, orden `ProductName`, `ProductId`. La última página tiene 2 filas.
- Estado del listado y del indicador: verificado. El alta autenticada de un producto no se ejecutó en esta sesión.

### Empleados

- Controlador: `EmployeesController`. Entidad: `Employee`.
- CRUD completo. La lista «Reporta a» muestra `Apellido, Nombre`.
- El índice ya no imprime la foto ni las notas largas; el detalle las conserva.
- Paginación: 9 empleados, 2 páginas (5 y 4). La página 3 se corrige a la 2.
- Indicadores: total 9, con jefe 8.
- Estado: verificado en el listado. No se insertó un empleado de prueba.

### Usuarios y roles

- `UserRolesController`, vistas Index y Edit, visible solo si el usuario está en `RolesName.Administrador`.
- No forma parte del CRUD Northwind. No se modificó en esta sesión y no se volvió a probar el flujo de login.

## 8.4 Código fuente

### Paginación común

Ruta: `Models/Paginacion.cs`. Clase: `Paginacion`.

```csharp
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
```

Función: un solo tamaño de página y la página pedida siempre cae entre 1 y la última. `Publicar` llena el `ViewBag` que lee `Views/Shared/_Pager.cshtml`.

### Listado de productos

Ruta: `Controllers/ProductsController.cs`. Método: `Index`.

```csharp
public async Task<IActionResult> Index(int pagina = 1)
{
    var consulta = _context.Products
        .Include(p => p.Category)
        .Include(p => p.Supplier)
        .OrderBy(p => p.ProductName)
        .ThenBy(p => p.ProductId);

    var total = await consulta.CountAsync();
    pagina = Paginacion.NormalizarPagina(pagina, total);
    var productos = await consulta
        .Skip((pagina - 1) * Paginacion.TamanoPagina)
        .Take(Paginacion.TamanoPagina)
        .ToListAsync();

    Paginacion.Publicar(this, pagina, total);
    ViewBag.TotalProductos = total;
    ViewBag.ConStock = await _context.Products.CountAsync(p => p.UnitsInStock > 0);
    ViewBag.PrecioMayor30 = await _context.Products.CountAsync(p => p.UnitPrice > 30);
    // GroupBy de proveedores y Join de Seafood: ver el método completo en el archivo
    return View(productos);
}
```

El método completo, incluidas las consultas de proveedores y de Seafood, está en las líneas 21-81 de ese archivo. `CountAsync` y el `Skip`/`Take` ocurren antes de `ToListAsync`. EF tradujo la página a SQL con `LIMIT` y `OFFSET` dentro de una subconsulta, y los `Include` se aplican solo a esas filas. Fragmento real del registro de esta sesión:

```sql
SELECT p.product_id, p.category_id, p.discontinued, p.product_name, ...
FROM (
    SELECT p.product_id, p.category_id, ...
    FROM products AS p
    ORDER BY p.product_name, p.product_id
    LIMIT @p1 OFFSET @p
) AS p0
LEFT JOIN categories AS c ON p0.category_id = c.category_id
LEFT JOIN suppliers AS s ON p0.supplier_id = s.supplier_id
ORDER BY p0.product_name, p0.product_id
```

Eso demuestra paginación en el servidor. No se hace `ToListAsync` de los 77 y luego `Skip` en memoria.

### Indicadores que sí se mostraron

| Indicador | Consulta | Dónde | Resultado medido |
| --- | --- | --- | --- |
| Total de productos | `Products.CountAsync()` | `ProductsController`, `Views/Products/Index.cshtml` y el inicio | 77 |
| Con stock | `CountAsync(p => p.UnitsInStock > 0)` | Productos | 72 |
| Precio mayor a 30 | `CountAsync(p => p.UnitPrice > 30)` | Productos | 24 |
| Stock en punto de reorden | `UnitsInStock <= ReorderLevel` | `HomeController`, tarjeta de inicio | 22 |
| Cinco proveedores con más productos | `GroupBy` compañía, `Count`, `OrderByDescending`, `Take(5)` | Productos, `ViewBag.TopProveedores` | Pavlova, Ltd.: 5 productos (aparece en la lista junto al reporte) |
| Mariscos (Seafood), 7 filas | `Join` producto–categoría–proveedor, filtro `CategoryName == "Seafood"`, orden país, compañía descendente, precio descendente, `Take(7)` | Productos, `ViewBag.Reporte` | Carnarvon Tigers — Pavlova, Ltd. — Australia — 62,50; Spegesild — Lyngbysild — Denmark — 12,00; Rogede sild — Denmark — 9,50; Escargots de Bourgogne — France — 13,25; Nord-Ost Matjeshering — Germany — 25,89; Ikura — Tokyo Traders — Japan — 31,00; Konbu — Mayumi's — Japan — 6,00 |
| Clientes UK cuyo cargo contiene Sales | `CountAsync` país UK e `ILike` sobre `ContactTitle` | Clientes, `ViewBag.Total` | 6 |
| Países distintos | `Select(c => c.Country).Distinct().CountAsync()` | Clientes | 21 |
| Cinco clientes con más unidades | `Join` clientes–pedidos–detalle, `Sum(Quantity)`, `Take(5)` | Clientes, `ViewBag.RankingUnidades` | Save-a-lot Markets 4958; Ernst Handel 4543; QUICK-Stop 3961; Hungry Owl All-Night Grocers 1684; Frankenversand 1525 |
| Pedidos | `Orders.CountAsync()` | Pedidos e inicio | 830 |
| Sin fecha de envío | `CountAsync(o => o.ShippedDate == null)` | Pedidos | 21 |
| Flete promedio | `AverageAsync(o => (decimal?)o.Freight)` | Pedidos | 78,24 |
| Cinco pares categoría–proveedor por unidades | `Join` pedido, detalle, producto, categoría y proveedor; `GroupBy`; `Sum` de unidades e importe | Pedidos, `ViewBag.Reporte` | Dairy Products — Gai pâturage: 3073 u. — 117981,18; Confections — Specialty Biscuits, Ltd.: 2851 u. — 46243,98; Dairy Products — Norske Meierier: 2526 u. — 43141,51; Dairy Products — Formaggi Fortini s.r.l.: 2500 u. — 48225,17; Seafood — New England Seafood Cannery: 2084 u. — 26590,98 |
| Empleados y con jefe | `CountAsync` y `CountAsync(e => e.ReportsTo != null)` | Empleados | 9 y 8 |

Los importes usan la cultura de la máquina (coma decimal) al formatear `F2`. El cálculo es de SQL, no un número escrito a mano.

### Validación

Ruta: `Models/ValidacionEntidades.cs`. Las entidades generadas siguen siendo `partial`. Los atributos viven en clases de metadatos (`ModelMetadataType`) para no reescribir el archivo generado. El pedido además implementa `IValidatableObject`:

```csharp
public partial class Order : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OrderDate is not null && RequiredDate is not null && RequiredDate < OrderDate)
        {
            yield return new ValidationResult(
                "La fecha requerida no puede ser anterior a la fecha del pedido.",
                new[] { nameof(RequiredDate) });
        }

        if (OrderDate is not null && ShippedDate is not null && ShippedDate < OrderDate)
        {
            yield return new ValidationResult(
                "La fecha de envío no puede ser anterior a la fecha del pedido.",
                new[] { nameof(ShippedDate) });
        }
    }
}
```

El rango del flete y del precio usa enteros (`Range(0, 99999999)`). Un rango escrito como texto `"99999999.99"` rompía la vista en esta cultura, porque `RangeAttribute` interpreta el punto con la cultura actual. Eso se detectó al abrir `/Orders/Create` (HTTP 500) y se corrigió.

Las vistas de alta ya incluían `asp-validation-for` y `_ValidationScriptsPartial` (jQuery Validate). Un cliente con código `AB`, compañía vacía y contacto de 40 caracteres devolvió «exactamente 5» y «obligatorio» sin guardar.

### Navegación

`Views/Shared/_Layout.cshtml` enlaza Inicio, Clientes, Pedidos, Productos, Empleados, Privacy y, solo para Administrador, Usuarios y roles. El inicio repite el acceso con tarjetas. `_Pager.cshtml` ofrece Primera, Anterior, número `página / total`, Siguiente y Última. En la primera y en la última, el extremo correspondiente es un `span` deshabilitado, no un enlace.

### Borrado con dependientes

Cada `DeleteConfirmed` llama a `SaveChangesAsync` dentro de `GuardarAsync`. Si PostgreSQL rechaza la fila por una clave foránea, `DbUpdateException` no se propaga como error 500: se guarda `TempData["ErrorReferencial"]` y el layout muestra una alerta. `DbUpdateConcurrencyException` se vuelve a lanzar, como hacía el código generado.

## 8.5 Pruebas

Entorno: copia local, user-secrets ya configurados, PostgreSQL en `127.0.0.1:5432`. No se usó el proceso publicado del puerto 5000. La prueba levantó `dotnet run --urls http://127.0.0.1:5253` con `ASPNETCORE_ENVIRONMENT=Development`.

| Comando / petición | Resultado | Qué demuestra | Estado |
| --- | --- | --- | --- |
| `dotnet build` | Compilación correcta, 0 errores. Advertencias NU1902 (Identity 10.0.3, gravedad moderada), NU1901 (NuGet, baja) y CS8602 en vistas Details/Delete ya existentes. | El proyecto compila con el SDK 10. | Hecho |
| Arranque y `GET /` | HTTP 200. Conteos 91, 830, 77, 9 y 22. | La cadena de user-secrets abre PostgreSQL y los `CountAsync` del inicio son reales. | Hecho |
| `GET /Products`, `?pagina=2`, `16`, `999`, `0` | 5, 5, 2, 2 y 5 filas. Textos: registros 1–5 de 77 página 1 de 16; 6–10 página 2; 76–77 página 16. Página 999 y 0 se ajustan. | Primera, última, página inválida y tamaño 5. | Hecho |
| `GET /Customers`, página 2 y 19 | 5, 5 y 1 fila. 91 registros, 19 páginas. | Última página con resto 1. | Hecho |
| `GET /Employees`, páginas 2 y 3 | 5 y 4 filas. Página 3 muestra la 2. «Fuller, Andrew» como jefe. Sin la biografía en el índice. | Paginación con pocos registros y relación. | Hecho |
| `GET /Orders`, páginas 83, 166 y 200 | 5 filas. Página 83: registros 411–415 de 830. Página 166 y 200: 826–830, página 166 de 166. | Página intermedia, última y tope superior. 166 = techo(830/5). | Hecho |
| `GET /Products/Details/1` | HTTP 200. | Details de producto. | Hecho |
| `GET /Customers/Create` y POST inválido | HTTP 200. Mensajes de código de 5 caracteres y campo obligatorio. | Validación de servidor. El HTML incluye `data-val` para el cliente. | Hecho |
| POST cliente `ZTEST` / «Auditoria Temporal» y POST Delete | Apareció en el listado. Tras borrar, `GET /Customers/Details/ZTEST` responde 404. En la base, `customer_id = 'ZTEST'` tiene 0 filas y `customers` sigue en 91. | Alta y baja reales, y limpieza. | Hecho |
| POST Delete de `ALFKI` | HTTP 200, alerta «tiene pedidos relacionados». El cliente sigue. | La FK `fk_orders_customers` se respeta. | Hecho |
| POST pedido con flete `-5` | HTTP 200, texto «El flete debe estar entre 0 y 99999999.» | Rango numérico. | Hecho |
| POST pedido fecha 2024-06-10, requerida 2024-06-01, envío 2024-06-02, flete 12 | HTTP 200, «no puede ser anterior». Cero filas con destinatario «Prueba validacion». | `IValidatableObject` y que la validación impide el INSERT. | Hecho |
| `GET /Products/Create` sin sesión | HTTP 302 a la página de login de Identity. | La autorización de productos sigue activa. | Hecho |
| Registro de comandos EF | `COUNT` y `LIMIT @p OFFSET @p` sobre `products`. | La página no se arma en memoria. | Hecho |

Pendiente, no declarado como verificado:

- Login, MFA, Google y el formulario de roles con un usuario real.
- Alta de producto o empleado con sesión de Vendedor o Administrador.
- Envío SMTP del pedido (el código lo intenta; no se forzó un correo).
- Aspecto en un navegador, ni el ancho de un teléfono. Las pruebas fueron HTTP y el HTML resultante (clases Bootstrap, `table-responsive`, paginación). No hay herramienta de navegador en esta sesión.
- El servicio ya publicado en el puerto 5000 no se reinició. Sigue con la compilación anterior hasta que se vuelva a publicar.

## 8.6 Respuestas para las siete preguntas

Redactadas desde el código. La frase en primera persona del estudiante queda para él.

1. Paginación en el cliente, en el servidor e híbrida. En el cliente se descargan todas las filas y el navegador corta la página: con 830 pedidos eso mueve toda la tabla en cada visita. En el servidor, la base aplica `ORDER BY`, `OFFSET` y `LIMIT` y solo viajan cinco filas; es lo que hace `Index` de pedidos, productos, clientes y empleados. Híbrida suele pedir al servidor un bloque mayor (por ejemplo 50) y paginar ese bloque en el cliente. Aquí no hay ese segundo corte: cada cambio de página es otra petición `?pagina=`.

2. `OrderBy` define un orden estable antes de cortar; sin él, `Skip` no tiene una página repetible. `Skip((pagina - 1) * 5)` salta los registros de las páginas anteriores. `Take(5)` se queda con la página. `CountAsync` cuenta en SQL (`SELECT count(*)`) para el total de páginas, sin traer las filas. En productos el orden es nombre e id. El SQL capturado lleva `ORDER BY` dentro de la subconsulta que tiene `LIMIT` y `OFFSET`.

3. Con 10.000 registros, traer todo y paginar en memoria cuesta memoria y red en cada request. `Skip`/`Take` dejan el coste en el índice y en el `OFFSET`. Un `OFFSET` grande (página 2.000) sigue leyendo las filas saltadas; para un catálogo de laboratorio de cientos o pocos miles de filas, como estos 830 pedidos, el plan actual es el que pide el enunciado. Una mejora posterior, si el volumen creciera, sería paginar por clave (`WHERE id < @ultimo`) en lugar de `OFFSET`.

4. Database First parte de una base que ya existe: el generador lee tablas, claves y tipos y escribe entidades y `DbContext`. Ventaja: el modelo no discute con Northwind y las longitudes (`customer_id` 5, `company_name` 40, `product_name` 40) coinciden con PostgreSQL. Dificultad: regenerar pisa los cambios hechos a mano en esos archivos. Por eso las validaciones están en `ValidacionEntidades.cs` con `ModelMetadataType`, y la paginación en otra clase. El generador de Identity (`aspnet-codegenerator identity`) cubre las pantallas de cuenta, no las tablas Northwind. Esta base también tiene migraciones aplicadas; mezclar «la base manda» con `InitialCreate` obliga a no volver a lanzar esa migración sobre tablas que ya existen.

5. Las relaciones se editan con listas (`SelectList` de categorías, proveedores, clientes, empleados, transportistas y jefe). La base es quien impide un id inexistente y quien impide borrar un padre con hijos: se comprobó con `ALFKI`. El controlador traduce `DbUpdateException` a un mensaje. No se configuró `ON DELETE CASCADE` en Northwind. Borrar un pedido que tiene líneas de detalle falla por `fk_order_details_orders`; el mismo patrón de `GuardarAsync` muestra el aviso. No se sacrificó un pedido real para repetir esa prueba.

6. Bootstrap 5.3.3: barra clara, fondo `#f4f7fb`, tablas con rayas y `table-responsive`, botones `btn-primary`, alertas y tarjetas en el inicio. El menú lleva a los cuatro módulos. Los formularios comparten `form-control` y el espaciado de `.form-group`. No se rediseñó Identity.

7. La dificultad que muestra el código, no una anécdota: los `Index` de productos y clientes habían quedado en el último ejercicio de LINQ (un filtro con `Skip`/`Take` de tres filas) y el de pedidos hacía `ToListAsync` de las 830 filas. Además, `OrdersController` pedía `IOrderNotificationService` y `Program.cs` no lo registraba, así que abrir pedidos fallaría al resolver el controlador. La corrección conserva los informes LINQ en `ViewBag` y pagina el listado. Otra falla encontrada al probar: `/var/lib/northwind/keys` existe por la publicación con Nginx, pero este usuario no puede leerla, y el token antifalsificación no se podía cifrar. En Development, si esa ruta no es usable y nadie fijó `DataProtection:KeysPath`, se usa el almacén del usuario. Mejora posible que el estudiante puede mencionar: autorizar también Clientes, Pedidos y Empleados; una pantalla para el detalle del pedido; no dejar `IndexTest` cargando todos los pedidos.

## 8.7 Historial de commits

Rama `master`. 16 commits antes de esta entrega. El requisito de al menos cinco ya se cumplía. Enlaces sobre https://github.com/ACLima21/NorthwindIntegral/commit/HASH

| Hash | Fecha | Mensaje | Qué aporta |
| --- | --- | --- | --- |
| 11bd5ac | 2026-12-20 | chore: initial commit before mfa-google feature | Punto de partida versionado. |
| 22d3f8f | 2026-12-20 | feat: notificación SMTP al crear pedido con plantilla HTML | Correo al crear un pedido. |
| bbb7be8 | 2026-12-20 | feat: MFA TOTP QR offline + Google OAuth + Program.cs cleanup | Segundo factor y Google. |
| 536814c | 2026-12-21 | refactor: reemplazar literales de rol por constantes RolesName | Constantes de rol. |
| 1f6f62d | 2026-12-21 | chore: agregar .gitignore y dejar de versionar bin/ y obj/ | Ignora bin, obj y secretos locales. |
| c26d7c0 | 2026-12-21 | feat: listar usuarios con su correo y sus roles | Listado de usuarios. |
| 930dc2a | 2026-12-21 | feat: formulario de casillas para editar roles de un usuario | Edición de roles. |
| 747fa28 | 2026-12-21 | feat: enlace Usuarios y roles visible solo para el administrador | Enlace condicional. |
| 8b7e132 | 2026-12-21 | feat: crear usuarios de laboratorio para Vendedor, Cliente y Consulta | Semilla de usuarios. |
| 0ede1aa | 2026-12-21 | feat: permitir al administrador asignar roles e invalidar la cookie | Cambio de rol e invalidación. |
| 2ce2047 | 2026-12-21 | feat: revalidar el SecurityStamp en cada petición de laboratorio | Revalidación del sello. |
| 12f904c | 2026-12-21 | refactor: mover RolesName a NorthwindWeb.Security | Namespace de roles. |
| 4fee20b | 2026-12-21 | fix: revisar el SecurityStamp cada minuto | Intervalo de un minuto. |
| 0ceeb39 | 2026-12-21 | Merge branch 'feature/vistas-roles' | Integración de las vistas de roles. |
| ed25ec6 | 2026-12-21 | feat: confiar en Nginx y persistir las claves de Data Protection | Proxy y claves. |
| 991116f | 2026-12-21 | feat: añadir la publicación con Nginx y systemd en Fedora | Documentación de publicación. `HEAD` al empezar esta sesión. |

El commit de esta sesión es `3f02ca0` (2026-12-22), mensaje «feat: paginar los módulos Northwind y dejar el laboratorio verificable». Añade la paginación de servidor, los indicadores sobre el listado completo, la validación, el registro de `IOrderNotificationService`, el arreglo de las claves de Data Protection en Development, el README y este archivo. Enlace: https://github.com/ACLima21/NorthwindIntegral/commit/3f02ca0 . No se hizo push. Si un commit posterior solo corrige una línea de este documento, el cambio funcional sigue siendo `3f02ca0`.

## 8.8 Conclusiones

Quedó funcionando, y probado por HTTP contra PostgreSQL local: inicio con conteos reales, listados de clientes, pedidos, productos y empleados a cinco filas por página, indicadores LINQ, validación de cliente y de fechas de pedido, alta y baja de un cliente de prueba, y negativa a borrar un cliente con pedidos. La compilación termina sin errores.

Sigue sin verificar en esta sesión el login completo, el correo, el alta de productos con rol y el sitio publicado del puerto 5000. Categorías, proveedores, transportistas, regiones, territorios, estados y el detalle de línea no tienen módulo propio: se usan como soporte de los cuatro módulos. `OrdersController.IndexTest` todavía puede cargar los 830 pedidos.

## 8.9 Referencias

- ASP.NET Core MVC: https://learn.microsoft.com/aspnet/core/mvc/overview
- EF Core, paginación con Skip y Take: https://learn.microsoft.com/ef/core/querying/
- EF Core, Database First / ingeniería inversa: https://learn.microsoft.com/ef/core/managing-schemas/scaffolding/
- EF Core y PostgreSQL (Npgsql): https://www.npgsql.org/efcore/
- Validación de modelos: https://learn.microsoft.com/aspnet/core/mvc/models/validation
- Identity: https://learn.microsoft.com/aspnet/core/security/authentication/identity
- User Secrets: https://learn.microsoft.com/aspnet/core/security/app-secrets
- Bootstrap 5.3: https://getbootstrap.com/docs/5.3/getting-started/introduction/
- PostgreSQL, claves foráneas: https://www.postgresql.org/docs/17/ddl-constraints.html

## 8.10 Matriz final

| Requisito | Estado final | Evidencia |
| --- | --- | --- |
| ASP.NET Core MVC | Completo y verificado | Controladores y vistas responden HTTP 200 en el puerto 5253. |
| Entity Framework Core y PostgreSQL | Completo y verificado | Consultas SQL en el registro y filas reales (91, 830, 77, 9). |
| Database First sobre Northwind | Implementado, con historial de migraciones ya aplicado | Mapeo snake_case en `NorthwindContext`. No se regeneró ni se migró de nuevo. |
| Bootstrap, contraste y tablas | Implementado. HTML verificado. Aspecto en navegador pendiente | `_Layout`, `site.css`, tablas `table-striped`, fondo claro. |
| LINQ y ViewBag | Completo y verificado | Tabla de indicadores de la sección 8.4, con cifras de esta base. |
| Paginación de servidor, 5 filas, OrderBy, Skip, Take, CountAsync | Completo y verificado | Páginas 1, 2, 16, 19, 83, 166 y los topes 0, 3, 200 y 999. SQL con LIMIT y OFFSET. |
| CRUD de los módulos existentes | Implementado. Clientes verificado de punta a punta. Resto de las lecturas verificado. Altas con rol, no | ZTEST creado y borrado. ALFKI protegido. Details de producto 200. |
| Validación de servidor y cliente | Completo y verificado en clientes y pedidos | Código de 5 caracteres, obligatorio, flete negativo, fechas cruzadas. |
| Claves foráneas | Completo y verificado en el borrado de cliente. El resto de los mensajes está en el código y no se provocó con datos reales | Alerta al borrar ALFKI. Listas de categoría, proveedor, empleado y transportista. |
| Menú y navegación | Completo y verificado en el HTML | Enlaces a los cuatro módulos y tarjetas del inicio. |
| Al menos cinco commits | Completo | 16 commits previos, del 20 y 21 de diciembre de 2026. |
| README reproducible sin secretos | Completo | `README.md`. |
| Login, MFA, Google, SMTP | Implementado, no verificado en esta sesión | Código previo en `Program.cs`, Identity y `OrderNotificationService`. |
| Módulos de categoría, proveedor, región, territorio, detalle de pedido | No aplicable al alcance que ya tenía el proyecto | Entidades y FK usadas desde productos y pedidos. No se inventaron controladores nuevos. |
