
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize]
public class PerfilController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly FotosCatalogo _fotos;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public PerfilController(AppDbContext context, IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _fotos = new FotosCatalogo(environment, "imgs/usuarios/");
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var usuario = await BuscarUsuarioAtual();

        if (usuario == null || usuario.Excluido)
            return NotFound();

        var perfil = ObterPerfil(usuario);

        if (perfil == null || !User.IsInRole(perfil))
            return Forbid();

        return View(new EditarUsuarioViewModel
        {
            NomeUsuario = usuario.NomeUsuario,
            Email = usuario.Email,
            TipoUsuario = perfil,
            CaminhoFoto = FotoDisponivel(usuario.CaminhoFoto),
            Celular = usuario.Cliente?.Celular,
            DataNascimento = usuario.Cliente?.DataNascimento
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(EditarUsuarioViewModel model)
    {
        var usuario = await BuscarUsuarioAtual();

        if (usuario == null || usuario.Excluido)
            return NotFound();

        var perfil = ObterPerfil(usuario);

        if (perfil == null || !User.IsInRole(perfil))
            return Forbid();

        model.TipoUsuario = perfil;
        model.CaminhoFoto = FotoDisponivel(usuario.CaminhoFoto);

        ValidarPerfil(perfil, model.NomeUsuario, model.DataNascimento);

        if (!ModelState.IsValid)
            return View(model);

        string email = model.Email.Trim();

        if (await _context.Usuario.AnyAsync(u =>
            u.Email == email && u.IdUsuario != usuario.IdUsuario))
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        if (!ModelState.IsValid)
            return View(model);

        usuario.NomeUsuarioCadastrado = model.NomeUsuario.Trim();
        usuario.Email = email;

        if (!string.IsNullOrWhiteSpace(model.Senha))
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (usuario.Cliente != null)
        {
            usuario.Cliente.Celular = model.Celular?.Trim();
            usuario.Cliente.DataNascimento = model.DataNascimento;
        }

        if (usuario.Administrador != null)
            usuario.Administrador.Nome = usuario.NomeUsuario;

        string? fotoAnterior = usuario.CaminhoFoto;
        var novaFoto = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            if (novaFoto != null)
                usuario.CaminhoFoto = "/" + novaFoto;

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _fotos.Remover(novaFoto);
            ModelState.AddModelError("", "Não foi possível salvar as alterações.");
            return View(model);
        }

        if (novaFoto != null)
            _fotos.Remover(fotoAnterior?.TrimStart('/'));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.NomeUsuario),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, perfil)
        };

        var identidade = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidade));

        TempData["MensagemSucesso"] = "Perfil atualizado com sucesso.";

        return RedirectToAction(nameof(Index));
    }

    private Task<Usuario?> BuscarUsuarioAtual()
    {
        string? id = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(id, out int idUsuario))
            return Task.FromResult<Usuario?>(null);

        return _context.Usuario
            .Include(u => u.Administrador)
            .Include(u => u.Cliente)
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
    }

    private static string? ObterPerfil(Usuario usuario)
    {
        if (usuario.Administrador != null && usuario.Cliente == null)
            return "Administrador";

        if (usuario.Cliente != null && usuario.Administrador == null)
            return "Cliente";

        return null;
    }

    private void ValidarPerfil(string perfil, string nome, DateOnly? nascimento)
    {
        if (perfil == "Administrador" && (nome ?? string.Empty).Trim().Length > 50)
            ModelState.AddModelError(nameof(EditarUsuarioViewModel.NomeUsuario), "O nome de usuário do administrador deve ter até 50 caracteres.");

        if (perfil == "Cliente" && nascimento.HasValue &&
            nascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("DataNascimento",
                "Informe uma data de nascimento anterior a hoje.");
        }
    }

    private string? FotoDisponivel(string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
            return null;

        if (caminho.StartsWith("//", StringComparison.Ordinal)
            || (Uri.TryCreate(caminho, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            return caminho;

        var arquivo = _environment.WebRootFileProvider.GetFileInfo(caminho.TrimStart('~', '/'));

        return arquivo.Exists && !arquivo.IsDirectory ? caminho : null;
    }
}
