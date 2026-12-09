using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

public class LoginController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Cadastro()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegistroViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("autenticacao")]
    public async Task<IActionResult> Cadastro(RegistroViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        
        string nome = model.Nome?.Trim() ?? string.Empty;
        if (model.SouAdministrador)
        {
            if (!CodigoValido(model.CodigoAdministrador))
                ModelState.AddModelError(nameof(model.CodigoAdministrador), "Código administrativo inválido ou cadastro administrativo indisponível.");

            if (nome.Length > 50)
                ModelState.AddModelError(nameof(model.Nome), "O nome de administrador deve ter até 50 caracteres.");
        }
        else if (model.DataNascimento.HasValue && model.DataNascimento.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(model.DataNascimento), "A data de nascimento não pode estar no futuro.");
        }

        if (!ModelState.IsValid) return View(model);

        string email = model.Email.Trim();
        if (await _context.Usuario.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Este e-mail já está cadastrado.");
            return View(model);
        }

        var usuario = new Usuario
        {
            Nome = nome,
            Email = email,
            NomeExibicao = string.IsNullOrWhiteSpace(model.NomeExibicao) ? null : model.NomeExibicao.Trim(),
            DataCadastro = DateTime.Now,
            Excluido = false
        };

        
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

       
        if (model.SouAdministrador)
        {
            usuario.Administrador = new Administrador
            {
                Nome = usuario.Nome,
                IdAdministradorNavigation = usuario
            };
        }
        else
        {
            usuario.Cliente = new Cliente
            {
                Celular = model.Celular?.Trim(),
                DataNascimento = model.DataNascimento,
                IdClienteNavigation = usuario
            };
        }

        _context.Usuario.Add(usuario);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Não foi possível criar a conta. Verifique os dados e tente novamente.");
            return View(model);
        }

        TempData["Sucesso"] = "Conta criada com sucesso! Entre com seu e-mail e senha.";
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("autenticacao")]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        if (!ModelState.IsValid) return View(model);

        var usuario = await _context.Usuario
            .Include(u => u.Administrador)
            .Include(u => u.Cliente)
            .FirstOrDefaultAsync(u => u.Email == model.Email.Trim() && !u.Excluido);

        if (usuario == null)
        {
            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View(model);
        }

        
        bool administrador = usuario.Administrador != null;
        bool cliente = usuario.Cliente != null;
        if (administrador == cliente)
        {
            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View(model);
        }

        PasswordVerificationResult resultado;
        try
        {
            resultado = _passwordHasher.VerifyHashedPassword(usuario, usuario.Senha, model.Senha);
        }
        catch (FormatException)
        {
            
            resultado = PasswordVerificationResult.Failed;
        }

        if (resultado == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View(model);
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);
            await _context.SaveChangesAsync();
        }

        string perfil = administrador ? "Administrador" : "Cliente";
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, perfil)
        };

        var identidade = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidade));

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Cadastro));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AcessoNegado() => View();

    
    private static bool CodigoValido(string? informado)
    {
        string? esperado = Environment.GetEnvironmentVariable("MUSICHUB_ADMIN_CODE");
        if (string.IsNullOrWhiteSpace(esperado) || esperado.Length < 32 || string.IsNullOrEmpty(informado))
            return false;

        
        byte[] hashEsperado = SHA256.HashData(Encoding.UTF8.GetBytes(esperado));
        byte[] hashInformado = SHA256.HashData(Encoding.UTF8.GetBytes(informado));
        return CryptographicOperations.FixedTimeEquals(hashEsperado, hashInformado);
    }
}
