using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using Microsoft.AspNetCore.Identity;
using NorthwindWeb.Areas.Identity.Data; //Luego de este comando dotnet aspnet-codegenerator identity --useDefaultUI
using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// MVC + Razor Pages
builder.Services.AddRazorPages();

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
    });

//Configuración del servicio de correo eletrónico
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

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
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.MapStaticAssets();

//La autenticación federada necesita de un proveedor, uno no maneja la authenticación del usuario.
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
