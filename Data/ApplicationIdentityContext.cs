using Microsoft.AspNetCore.Identity;
/*Para esta libería instalar esto:
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 10.0.0*/
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace NorthwindWeb.Data;

public sealed class ApplicationIdentityContext
    : IdentityDbContext<IdentityUser>
{
    public ApplicationIdentityContext(
        DbContextOptions<ApplicationIdentityContext> options)
        : base(options) { }
}