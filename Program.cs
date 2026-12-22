using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using Microsoft.AspNetCore.Identity;
using NorthwindWeb.Areas.Identity.Data; //Luego de este comando dotnet aspnet-codegenerator identity --useDefaultUI
using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// MVC + Razor Pages. La carpeta Manage de Identity cambia credenciales,
// el autenticador y los códigos de recuperación: exige sesión.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeAreaFolder("Identity", "/Account/Manage");
});

// Database First: DbContext generado desde Northwind
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("NorthwindConnection")
    )
);

// Identity DbContext
builder.Services.AddDbContext<ApplicationIdentityContext>(options =>
    options.UseNpgsql(builder.Configuration
        .GetConnectionString("NorthwindIdentity")));

// Google OAuth — credentials must be supplied via user-secrets (never in appsettings.json)
var googleClientId = builder.Configuration["Authentication:Google:ClientId"]
    ?? throw new InvalidOperationException(
        "Falta Authentication:Google:ClientId en configuración o user-secrets.");
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]
    ?? throw new InvalidOperationException(
        "Falta Authentication:Google:ClientSecret en configuración o user-secrets.");

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationIdentityContext>();

// Los roles viajan en la cookie como claims. Identity solo vuelve a comparar
// el SecurityStamp cada ValidationInterval (30 minutos de fábrica): hasta
// entonces la petición sigue autorizada con los roles del inicio de sesión.
// Al guardar un cambio de rol se renueva ese sello y la cookie deja de
// coincidir. Un intervalo de cero consulta la base en cada petición de cada
// usuario. Un minuto consigue el mismo efecto — la siguiente revisión rechaza
// la cookie y la sesión nueva carga los roles actuales — sin ese costo.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

// Google is registered separately so the IdentityBuilder chain stays clean
builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        // CallbackPath stays at default: /signin-google
        // Un estado OAuth ausente o inválido no debe convertirse en un error 500
        // ni dejar una sesión. Se vuelve al login sin copiar el detalle remoto.
        options.Events.OnRemoteFailure = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("GoogleAuth");
            logger.LogWarning(
                "El inicio con Google no pudo completarse ({ExceptionType}).",
                context.Failure?.GetType().Name);
            context.Response.Redirect("/Identity/Account/Login");
            context.HandleResponse();
            return Task.CompletedTask;
        };
    });

//Configuración del servicio de correo eletrónico
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddTransient<IOrderNotificationService, OrderNotificationService>();

// Nginx termina TLS en https://localhost y reenvía a Kestrel por
// http://127.0.0.1:5000. Sin estos encabezados la app cree que la petición
// es http: Identity y Google arman redirect_uri en http y el login falla.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // El valor por defecto ya confía en 127.0.0.0/8. Dejamos 127.0.0.1
    // explícito: si el proxy no es de confianza, X-Forwarded-Proto se
    // ignora, el esquema sigue en http y UseHttpsRedirection entra en
    // bucle con Nginx.
    options.KnownProxies.Add(IPAddress.Loopback);
});

// Las cookies de Identity (sesión y segundo factor) se cifran con Data
// Protection. Si las claves solo viven en memoria, cada reinicio del
// servicio las regenera, cierra las sesiones y rompe el segundo factor.
// SetApplicationName fija el anillo para que no cambie entre despliegues.
const string defaultDataProtectionKeysPath = "/var/lib/northwind/keys";
var configuredKeysPath = builder.Configuration["DataProtection:KeysPath"];
var keysPath = string.IsNullOrWhiteSpace(configuredKeysPath)
    ? defaultDataProtectionKeysPath
    : configuredKeysPath;

var dataProtection = builder.Services
    .AddDataProtection()
    .SetApplicationName("Northwind");

// La ruta se lee de DataProtection:KeysPath y, si no está, vale la de
// producción. En desarrollo esa carpeta no tiene por qué existir: si no se
// puede crear y nadie configuró otra ruta, se deja el almacén por defecto
// del usuario y la app arranca igual.
var keysDirectory = new DirectoryInfo(keysPath);
var persistDataProtectionKeys = true;
if (!keysDirectory.Exists)
{
    try
    {
        keysDirectory.Create();
    }
    catch (Exception ex) when (
        builder.Environment.IsDevelopment()
        && ex is IOException or UnauthorizedAccessException
        && string.IsNullOrWhiteSpace(configuredKeysPath))
    {
        persistDataProtectionKeys = false;
    }
}

// La publicación con systemd usa /var/lib/northwind/keys. Si esa carpeta
// existe pero el usuario de desarrollo no puede leerla, el anillo falla y
// los formularios (antiforgery) no se pueden cifrar. Sin una ruta explícita
// se vuelve al almacén por defecto del usuario.
if (persistDataProtectionKeys
    && builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(configuredKeysPath)
    && !PuedeUsarDirectorioDeClaves(keysDirectory))
{
    persistDataProtectionKeys = false;
}

if (persistDataProtectionKeys)
{
    dataProtection.PersistKeysToFileSystem(keysDirectory);
}

var app = builder.Build();

//Para comprobar que Adán y Eva están creados
if (app.Environment.IsDevelopment())
{
    await NorthwindWeb.Security.IdentitySeed.RunAsync(
        app.Services, app.Configuration);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// El orden importa: UseForwardedHeaders tiene que correr antes de HSTS,
// UseHttpsRedirection, UseAuthentication y cualquier middleware que lea
// Request.Scheme o arme una URL absoluta. Si va después, esas piezas ven
// el http interno de Kestrel. Identity y Google redirigen a http y el
// login detrás del proxy falla.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.MapStaticAssets();

//La autenticación federada necesita de un proveedor, uno no maneja la authenticación del usuario.
// Con el proxy de loopback aceptado, Request.Scheme ya es https cuando
// Nginx terminó TLS. Este middleware solo redirige si el esquema es http,
// así que la petición que entró por https://localhost no se reenvía otra
// vez y no hay bucle. El bucle aparecería si X-Forwarded-Proto se ignorara.
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages();

app.Run();

static bool PuedeUsarDirectorioDeClaves(DirectoryInfo directorio)
{
    try
    {
        var sonda = Path.Combine(directorio.FullName, ".write-probe");
        using (new FileStream(sonda, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
        }

        File.Delete(sonda);
        return true;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
        return false;
    }
}

public partial class Program;
