using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using DotNetEnv;

Env.Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ConexaoPadrao")));

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/Index";
        options.AccessDeniedPath = "/Login/AcessoNegado";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;

        
        options.Events.OnValidatePrincipal = async context =>
        {
            var principal = context.Principal;
            bool valido = false;
            if (int.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int id))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var usuario = await db.Usuario.AsNoTracking()
                    .Include(u => u.Administrador).Include(u => u.Cliente)
                    .FirstOrDefaultAsync(u => u.IdUsuario == id && !u.Excluido);
                if (usuario != null && principal != null)
                {
                    bool admin = usuario.Administrador != null;
                    bool cliente = usuario.Cliente != null;
                    valido = admin != cliente && principal.IsInRole(admin ? "Administrador" : "Cliente");
                }
            }
            if (!valido)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();


builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("autenticacao", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();


app.MapControllerRoute(name: "entrada", pattern: "",
    defaults: new { controller = "Login", action = "Cadastro" });

app.MapControllerRoute(name: "default", pattern: "{controller}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
