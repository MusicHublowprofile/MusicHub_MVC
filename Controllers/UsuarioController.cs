using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly FotosCatalogo _fotos;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context, IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _fotos = new FotosCatalogo(environment, "imgs/usuarios/");
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, string? tipoUsuario, bool? excluido)
    {
        var consulta = _context.Usuario.AsNoTracking()
            .Include(u => u.Administrador)
            .Include(u => u.Cliente)
            .AsQueryable();

        ViewBag.Total = await _context.Usuario.CountAsync();
        ViewBag.Administradores = await _context.Usuario.CountAsync(u => u.Administrador != null && u.Cliente == null);
        ViewBag.Clientes = await _context.Usuario.CountAsync(u => u.Cliente != null && u.Administrador == null);
        ViewBag.Busca = busca;
        ViewBag.TipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;

        if (!string.IsNullOrWhiteSpace(busca))
        {
            busca = busca.Trim();
            consulta = consulta.Where(u => u.Email.Contains(busca)
                || (u.NomeUsuarioCadastrado != null && u.NomeUsuarioCadastrado.Trim() != ""
                    ? u.NomeUsuarioCadastrado.Contains(busca)
                    : (Usuario.PrefixoNomeUsuario + u.IdUsuario).Contains(busca)));
        }
        if (tipoUsuario == "Administrador")
            consulta = consulta.Where(u => u.Administrador != null && u.Cliente == null);
        else if (tipoUsuario == "Cliente")
            consulta = consulta.Where(u => u.Cliente != null && u.Administrador == null);

        if (excluido.HasValue)
            consulta = consulta.Where(u => u.Excluido == excluido.Value);

        var usuarios = await consulta
            .OrderBy(u => u.NomeUsuarioCadastrado != null && u.NomeUsuarioCadastrado.Trim() != ""
                ? u.NomeUsuarioCadastrado.Trim()
                : Usuario.PrefixoNomeUsuario + u.IdUsuario)
            .ThenBy(u => u.IdUsuario)
            .ToListAsync();
        foreach (var usuario in usuarios)
            usuario.CaminhoFoto = FotoDisponivel(usuario.CaminhoFoto);

        return View(usuarios);
    }

    [HttpGet]
    public IActionResult Cadastrar() => View(new CadastrarUsuarioViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Cliente" && model.TipoUsuario != "Administrador")
            ModelState.AddModelError("TipoUsuario", "Selecione um perfil válido.");

        if (model.TipoUsuario == "Administrador")
            ValidarNomeAdministrador(model.NomeUsuario);
        if (!ModelState.IsValid) return View(model);

        if (await _context.Usuario.AnyAsync(u => u.Email == (model.Email ?? string.Empty).Trim()))
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");

        if (!ModelState.IsValid) return View(model);

        var nomeUsuario = model.NomeUsuario.Trim();
        var usuario = new Usuario
        {
            NomeLegado = nomeUsuario,
            NomeUsuarioCadastrado = nomeUsuario,
            Email = model.Email.Trim(),
            DataCadastro = DateTime.Now,
            Excluido = false
        };
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (model.TipoUsuario == "Cliente")
            usuario.Cliente = new Cliente { IdClienteNavigation = usuario };
        else
            usuario.Administrador = new Administrador { IdAdministradorNavigation = usuario,
                Nome = nomeUsuario };

        var novaFoto = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            usuario.CaminhoFoto = novaFoto == null ? null : "/" + novaFoto;
            _context.Usuario.Add(usuario);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _fotos.Remover(novaFoto);
            ModelState.AddModelError("", "Não foi possível salvar o usuário. Confira os dados e tente novamente.");
            return View(model);
        }
        TempData["Sucesso"] = "Usuário cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var usuario = await BuscarUsuario(id);
        if (usuario == null || usuario.Excluido) return NotFound();
        var perfil = ObterPerfil(usuario);
        if (perfil == null) return BadRequest("Usuário com perfil inconsistente.");
        return View(new EditarUsuarioViewModel
        {
            IdUsuario = usuario.IdUsuario, NomeUsuario = usuario.NomeUsuario,
            Email = usuario.Email,
            TipoUsuario = perfil, CaminhoFoto = FotoDisponivel(usuario.CaminhoFoto),
            Celular = usuario.Cliente?.Celular, DataNascimento = usuario.Cliente?.DataNascimento
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar([FromRoute] int id, EditarUsuarioViewModel model)
    {
        if (id != model.IdUsuario) return BadRequest();
        var usuario = await BuscarUsuario(id);
        if (usuario == null || usuario.Excluido) return NotFound();
        var perfil = ObterPerfil(usuario);
        if (perfil == null) return BadRequest("Usuário com perfil inconsistente.");
        model.TipoUsuario = perfil;
        model.CaminhoFoto = FotoDisponivel(usuario.CaminhoFoto);

        ValidarPerfil(perfil, model.NomeUsuario, model.DataNascimento);
        if (!ModelState.IsValid) return View(model);
        if (await _context.Usuario.AnyAsync(u => u.Email == (model.Email ?? string.Empty).Trim() && u.IdUsuario != id))
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        if (!ModelState.IsValid) return View(model);

        usuario.NomeUsuarioCadastrado = model.NomeUsuario.Trim();
        usuario.Email = model.Email.Trim();
        if (!string.IsNullOrWhiteSpace(model.Senha))
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);
        if (usuario.Cliente != null)
        {
            usuario.Cliente.Celular = model.Celular?.Trim();
            usuario.Cliente.DataNascimento = model.DataNascimento;
        }
        if (usuario.Administrador != null) usuario.Administrador.Nome = usuario.NomeUsuario;

        string? fotoAnterior = usuario.CaminhoFoto;
        var novaFoto = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            if (novaFoto != null) usuario.CaminhoFoto = "/" + novaFoto;
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _fotos.Remover(novaFoto);
            ModelState.AddModelError("", "Não foi possível salvar as alterações.");
            return View(model);
        }
        if (novaFoto != null) _fotos.Remover(fotoAnterior?.TrimStart('/'));
        TempData["Sucesso"] = "Usuário atualizado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Excluir([FromRoute] int id)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString())
        {
            TempData["Erro"] = "Você não pode excluir a própria conta.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await using var transacao = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var usuario = await BuscarUsuario(id);
            if (usuario == null) return NotFound();
            if (usuario.Excluido) return RedirectToAction(nameof(Index));

            if (ObterPerfil(usuario) == "Administrador" && !await _context.Usuario.AnyAsync(u =>
                u.IdUsuario != id && !u.Excluido && u.Administrador != null && u.Cliente == null))
            {
                TempData["Erro"] = "Mantenha pelo menos um administrador ativo.";
                return RedirectToAction(nameof(Index));
            }

            usuario.Excluido = true;
            await _context.SaveChangesAsync();
            await transacao.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException)
        {
            TempData["Erro"] = "Não foi possível excluir o usuário. Tente novamente.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Sucesso"] = "Usuário excluído com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Usuario?> BuscarUsuario(int id) => _context.Usuario
        .Include(u => u.Administrador).Include(u => u.Cliente)
        .FirstOrDefaultAsync(u => u.IdUsuario == id);

    private static string? ObterPerfil(Usuario usuario)
    {
        if (usuario.Administrador != null && usuario.Cliente == null) return "Administrador";
        if (usuario.Cliente != null && usuario.Administrador == null) return "Cliente";
        return null;
    }

    private void ValidarPerfil(string perfil, string nome, DateOnly? nascimento)
    {
        if (perfil == "Administrador")
            ValidarNomeAdministrador(nome);
        if (perfil == "Cliente" && nascimento.HasValue && nascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError("DataNascimento", "Informe uma data de nascimento anterior a hoje.");
    }

    private void ValidarNomeAdministrador(string? nomeUsuario)
    {
        if (nomeUsuario?.Trim().Length > 50)
            ModelState.AddModelError(nameof(EditarUsuarioViewModel.NomeUsuario),
                "O nome de usuário do administrador deve ter até 50 caracteres.");
    }

    private string? FotoDisponivel(string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return null;
        if (caminho.StartsWith("//", StringComparison.Ordinal)
            || (Uri.TryCreate(caminho, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            return caminho;

        var arquivo = _environment.WebRootFileProvider.GetFileInfo(caminho.TrimStart('~', '/'));
        return arquivo.Exists && !arquivo.IsDirectory ? caminho : null;
    }
}
