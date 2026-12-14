using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using DotNetEnv;

Env.Load();
bool recalcularTotais = args.Length == 1 && args[0] == "--recalcular-totais";
var builder = WebApplication.CreateBuilder(recalcularTotais ? Array.Empty<string>() : args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ConexaoPadrao")));
builder.Services.AddScoped<AcessoCurtidas>();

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
            if (principal?.Identity is ClaimsIdentity identidade
                && int.TryParse(identidade.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int id))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var usuario = await db.Usuario.AsNoTracking()
                    .Select(u => new
                    {
                        u.IdUsuario,
                        u.Excluido,
                        u.NomeUsuarioCadastrado,
                        u.Email,
                        Administrador = u.Administrador != null,
                        Cliente = u.Cliente != null
                    })
                    .FirstOrDefaultAsync(u => u.IdUsuario == id && !u.Excluido);
                if (usuario != null)
                {
                    valido = usuario.Administrador != usuario.Cliente
                        && principal.IsInRole(usuario.Administrador ? "Administrador" : "Cliente");

                    if (valido)
                    {
                        // Reflete edições do cadastro nesta requisição, sem renovar a validade do cookie.
                        AtualizarClaim(identidade, ClaimTypes.Name,
                            Usuario.ObterNomeUsuario(usuario.IdUsuario, usuario.NomeUsuarioCadastrado));
                        AtualizarClaim(identidade, ClaimTypes.Email, usuario.Email);
                    }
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

if (recalcularTotais)
{
    await using var escopo = app.Services.CreateAsyncScope();
    var banco = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    await TotaisCatalogo.RecalcularTudoAsync(banco);
    Console.WriteLine("Totais de álbuns e playlists atualizados.");
    return;
}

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

static void AtualizarClaim(ClaimsIdentity identidade, string tipo, string valor)
{
    var claim = identidade.FindFirst(tipo);
    if (claim?.Value == valor) return;

    identidade.TryRemoveClaim(claim);
    identidade.AddClaim(new Claim(tipo, valor));
}
