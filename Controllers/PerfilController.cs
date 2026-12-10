
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize]
public class PerfilController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public PerfilController(AppDbContext context, IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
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
            Nome = usuario.Nome,
            Email = usuario.Email,
            NomeExibicao = usuario.NomeExibicao,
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

        ValidarPerfil(perfil, model.Nome, model.DataNascimento);

        if (!ModelState.IsValid)
            return View(model);

        await ValidarFoto(model.Foto);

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

        usuario.Nome = model.Nome.Trim();
        usuario.Email = email;
        usuario.NomeExibicao = model.NomeExibicao?.Trim();

        if (!string.IsNullOrWhiteSpace(model.Senha))
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (usuario.Cliente != null)
        {
            usuario.Cliente.Celular = model.Celular?.Trim();
            usuario.Cliente.DataNascimento = model.DataNascimento;
        }

        if (usuario.Administrador != null)
            usuario.Administrador.Nome = usuario.Nome;

        string? fotoAnterior = usuario.CaminhoFoto;
        string? novaFoto = null;

        try
        {
            novaFoto = await SalvarFoto(model.Foto);

            if (novaFoto != null)
                usuario.CaminhoFoto = novaFoto;

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            RemoverFoto(novaFoto);
            ModelState.AddModelError("", "Não foi possível salvar as alterações.");
            return View(model);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RemoverFoto(novaFoto);
            ModelState.AddModelError("Foto", "Não foi possível salvar a imagem.");
            return View(model);
        }

        if (novaFoto != null)
            RemoverFoto(fotoAnterior);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.Nome),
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
            ModelState.AddModelError("Nome", "O nome do administrador deve ter até 50 caracteres.");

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

    private async Task ValidarFoto(IFormFile? foto)
    {
        if (foto == null)
            return;

        var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();

        if (foto.Length < 12 || foto.Length > 5 * 1024 * 1024)
        {
            ModelState.AddModelError("Foto", "Envie uma imagem válida de até 5 MB.");
            return;
        }

        byte[] bytes = new byte[12];

        using var stream = foto.OpenReadStream();
        await stream.ReadExactlyAsync(bytes);

        bool valida = extensao switch
        {
            ".jpg" or ".jpeg" => bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".png" => bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => bytes.Take(4).SequenceEqual("RIFF"u8.ToArray())
                && bytes.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray()),
            _ => false
        };

        if (!valida)
            ModelState.AddModelError("Foto", "Selecione uma imagem JPG, PNG ou WebP válida.");
    }

    private async Task<string?> SalvarFoto(IFormFile? foto)
    {
        if (foto == null)
            return null;

        var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");
        Directory.CreateDirectory(pasta);

        var nome = Guid.NewGuid().ToString("N") +
            Path.GetExtension(foto.FileName).ToLowerInvariant();

        var caminho = Path.Combine(pasta, nome);

        try
        {
            using var stream = new FileStream(caminho, FileMode.CreateNew);
            await foto.CopyToAsync(stream);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RemoverFoto("/imgs/usuarios/" + nome);
            throw;
        }

        return "/imgs/usuarios/" + nome;
    }

    private void RemoverFoto(string? caminho)
    {
        const string prefixo = "/imgs/usuarios/";

        if (caminho == null || !caminho.StartsWith(prefixo, StringComparison.Ordinal))
            return;

        var nome = caminho[prefixo.Length..];

        if (nome != Path.GetFileName(nome) ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(nome), "N", out _))
            return;

        try
        {
            System.IO.File.Delete(
                Path.Combine(_environment.WebRootPath, "imgs", "usuarios", nome));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
