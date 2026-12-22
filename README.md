# Northwind Integral

Aplicación web de laboratorio sobre la base Northwind. Permite consultar y mantener clientes, pedidos, productos y empleados con ASP.NET Core MVC, Entity Framework Core y PostgreSQL. Incluye Identity (roles, confirmación de correo, segundo factor y Google) y un aviso por correo al crear un pedido.

Repositorio: https://github.com/ACLima21/NorthwindIntegral

## Tecnologías

| Pieza | Versión comprobada en esta máquina |
| --- | --- |
| SDK de .NET | 10.0.115 |
| Plataforma del proyecto | `net10.0` (`NorthwindWeb.csproj`) |
| Entity Framework Core | 10.0.15 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |
| ASP.NET Core Identity UI | 10.0.3 |
| Autenticación Google | 10.0.0 |
| MailKit | 5.0.0 |
| Generador de código | Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.3 |
| Bootstrap | 5.3.3 |
| PostgreSQL | 17.12, en el contenedor local `postgres-db` |

## Estructura

- `Controllers/`: Clientes, pedidos, productos, empleados, inicio y roles.
- `Models/`: entidades alineadas con las tablas Northwind, paginación y validación.
- `Data/NorthwindContext.cs`: contexto de Northwind.
- `Data/ApplicationIdentityContext.cs`: contexto de Identity.
- `Views/`: Razor y la barra de páginas `_Pager.cshtml`.
- `Areas/Identity/`: pantallas de cuenta.
- `Security/`: nombres de rol y alta de usuarios de laboratorio.
- `Services/`: correo SMTP y aviso de pedido creado.
- `Migrations/` y `Data/Migrations/Identity/`: historial de EF Core ya aplicado en la base local.
- `deploy/PUBLICACION.md`: publicación con Nginx y systemd. No hace falta para el laboratorio en local.

## Requisitos previos

- SDK de .NET 10.
- PostgreSQL accesible en `localhost` puerto `5432`, con la base `northwind` ya cargada.
- User Secrets del proyecto (`UserSecretsId` en `NorthwindWeb.csproj`).

En esta computadora PostgreSQL corre en Docker (`postgres-db`, imagen `postgres:17`) y publica solo `127.0.0.1:5432`. El cliente `psql` no está en el PATH del sistema; se puede usar `docker exec postgres-db psql -U postgres -d northwind`.

## Dependencias

```bash
dotnet restore
dotnet build
```

## PostgreSQL y la base Northwind

La base local ya contiene el esquema Northwind en minúsculas (`customers`, `orders`, `order_details`, `products`, `employees`, `categories`, `suppliers`, `shippers`, `region`, `territories`, `employee_territories`, `us_states`) y las tablas de Identity.

No hay un script `.sql` dentro del repositorio. Si hay que reconstruir la base en otra máquina, hace falta un volcado Northwind para PostgreSQL y, después, las migraciones de Identity. No ejecutes `dotnet ef database update` sobre una base que ya tiene esas tablas: `20261127123203_InitialCreate` intenta crearlas de nuevo.

El contexto mapea columnas `snake_case` y las restricciones `pk_` / `fk_` existentes. Ese mapeo es el de un modelo generado desde la base (Database First). Las migraciones que aparecen en `__EFMigrationsHistory` son el historial posterior de EF Core, no un reemplazo del esquema.

## User Secrets

El id está en `NorthwindWeb.csproj`. Los valores viven fuera del repositorio. Claves que la aplicación espera, sin incluir sus valores:

- `ConnectionStrings:NorthwindConnection`
- `ConnectionStrings:NorthwindIdentity`
- `Authentication:Google:ClientId` y `Authentication:Google:ClientSecret`
- `Email:SmtpHost`, `Email:SmtpPort`, `Email:Username`, `Email:Password`, `Email:FromName`, `Email:NotificationTo`
- `BootstrapAdmin:Email` y `BootstrapAdmin:Password`
- `DemoVendedor`, `DemoCliente` y `DemoConsulta`, cada uno con `Email` y `Password`

Comprobar solo los nombres:

```bash
dotnet user-secrets list --project .
```

Ejemplo para definir la conexión, sustituyendo los datos reales fuera de cualquier archivo versionado:

```bash
dotnet user-secrets set "ConnectionStrings:NorthwindConnection" "Host=localhost;Port=5432;Database=northwind;Username=postgres;Password=EL_PASSWORD"
dotnet user-secrets set "ConnectionStrings:NorthwindIdentity" "Host=localhost;Port=5432;Database=northwind;Username=postgres;Password=EL_PASSWORD"
```

`appsettings.json` no lleva contraseñas. `appsettings.Development.json` está en `.gitignore`.

## Ejecución

```bash
dotnet run --launch-profile http
```

El perfil `http` escucha en `http://localhost:5253`. El perfil `https` usa `https://localhost:7158` y `http://localhost:5253`.

Hay otra copia publicada por systemd en `/var/www/northwind`, detrás de Nginx en el puerto 5000. `dotnet run` en esta carpeta no sustituye ese servicio. Si `/var/lib/northwind/keys` existe pero el usuario actual no puede leerla, en Development la aplicación usa el almacén de claves del usuario para poder cifrar los formularios.

## Módulos

| Módulo | Ruta | Qué hace |
| --- | --- | --- |
| Inicio | `/` | Totales de clientes, pedidos, productos y empleados, y productos en punto de reorden. |
| Clientes | `/Customers` | CRUD, cinco filas por página, indicadores LINQ. |
| Pedidos | `/Orders` | CRUD con cliente, empleado y transportista. Al crear, intenta avisar por correo. |
| Productos | `/Products` | Listado para todos. Crear y editar: Administrador o Vendedor. Eliminar: Administrador. |
| Empleados | `/Employees` | CRUD y relación «reporta a». |
| Usuarios y roles | `/UserRoles` | Solo Administrador. |

La paginación es de servidor: `OrderBy`, `CountAsync`, `Skip` y `Take`, con cinco registros por página. Los indicadores se calculan en la base y viajan en `ViewBag`.

## Funciones principales

- Relaciones de Northwind en los formularios (listas de categoría, proveedor, cliente, empleado, transportista y jefe).
- Validación de servidor y de cliente (longitud, obligatoriedad, rangos y coherencia de fechas del pedido).
- Si una clave foránea impide borrar o guardar, la aplicación muestra un mensaje y no deja la operación a medias.
- Identity con roles Administrador, Vendedor, Cliente y Consulta.
- Segundo factor TOTP en `/Identity/Account/Manage/TwoFactorAuthentication`, con código QR local (`wwwroot/lib/qrcode/qrcode.min.js`) y diez códigos de recuperación.
- Inicio de sesión con Google (`Authentication:Google:ClientId` y `Authentication:Google:ClientSecret`). La redirección de vuelta es `/signin-google`. En local, con el perfil `https`, la URI completa es `https://localhost:7158/signin-google`; con el perfil `http`, `http://localhost:5253/signin-google`; detrás de Nginx, `https://localhost/signin-google`. Esa URI tiene que estar registrada en la consola del proveedor. Google no asigna roles.
- Al crear un pedido, después de `SaveChanges`, se envía un HTML (`Services/EmailTemplates/PedidoCreado.html`) al destinatario `Email:NotificationTo`. Si SMTP falla, el pedido permanece y el listado muestra un aviso. La conexión SMTP se reintenta una vez; el envío del mensaje, no.

El formulario de alta de pedido no captura líneas de detalle. El correo incluye los datos de cabecera que sí se guardan (número, fecha, cliente, destino y flete). La tabla de líneas queda vacía hasta que exista una operación que las registre.
