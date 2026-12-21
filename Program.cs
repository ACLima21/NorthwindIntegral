using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using Microsoft.AspNetCore.Identity;
using NorthwindWeb.Areas.Identity.Data; //Luego de este comando dotnet aspnet-codegenerator identity --useDefaultUI
using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// MVC
builder.Services.AddControllersWithViews();

// Database First: DbContext generado desde Northwind
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("NorthwindConnection")
    )
);

// Después del registro existente de NorthwindContext y MVC:
/*Se debe instalar este paquete para que valga:
dotnet add package Microsoft.AspNetCore.Identity.UI --version 10.0.0*/
builder.Services.AddRazorPages();
builder.Services.AddDbContext<ApplicationIdentityContext>(options =>
    options.UseNpgsql(builder.Configuration
        .GetConnectionString("NorthwindIdentity")));

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true; // clases 1 y 2
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationIdentityContext>();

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
