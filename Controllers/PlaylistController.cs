using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Cliente,Administrador")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class PlaylistController(AppDbContext context, IWebHostEnvironment ambiente, AcessoCurtidas acesso) : Controller
{
    private const int TamanhoPagina = 24;
    private readonly FotosCatalogo _fotos = new(ambiente, "imgs/playlists/");
    private int IdUsuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IQueryable<Playlist> Proprias => context.Playlist.Where(p => p.IdUsuario == IdUsuario);
    private bool AceitaJson => Request.GetTypedHeaders().Accept?.Any(t => t.MediaType.Value == "application/json") == true;

    [HttpGet]
    public async Task<IActionResult> Index(string? busca)
    {
        busca = busca?.Trim();
        var consulta = Proprias.AsNoTracking();
        if (!string.IsNullOrEmpty(busca))
            consulta = consulta.Where(p => p.Nome.Contains(busca));

        ViewBag.Busca = busca;
        if (await acesso.PermitidoAsync(User))
            ViewBag.QuantidadeCurtidas = await context.Favorito.CountAsync(f => f.IdUsuario == IdUsuario);
        return View(await Resumos(consulta).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Detalhes(int id)
    {
        var playlist = await Proprias.AsNoTracking().Where(p => p.IdPlaylist == id)
            .Select(p => new { p.Nome, p.CaminhoImagem, p.IdUsuarioNavigation.NomeUsuarioCadastrado })
            .SingleOrDefaultAsync();
        if (playlist == null) return NotFound();

        var musicas = await MusicasDoCatalogo()
            .Where(m => m.Playlist_Musica.Any(v => v.IdPlaylist == id))
            .OrderBy(m => m.Playlist_Musica.Where(v => v.IdPlaylist == id).Min(v => v.IdPlaylist_Musica))
            .ToListAsync();

        var curtidas = await CurtidasDasMusicas(musicas.Select(m => m.IdMusica).ToArray());
        return View(new DetalhesPlaylistViewModel(id, playlist.Nome, playlist.CaminhoImagem,
            Usuario.ObterNomeUsuario(IdUsuario, playlist.NomeUsuarioCadastrado), musicas, curtidas));
    }

    [HttpGet]
    public IActionResult Cadastrar() => View(new CadastrarPlaylistViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Cadastrar(CadastrarPlaylistViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var capa = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        var playlist = new Playlist
        {
            Nome = model.Nome.Trim(),
            IdUsuario = IdUsuario,
            QuantidadeMusicas = 0,
            CaminhoImagem = capa
        };
        context.Playlist.Add(playlist);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _fotos.Remover(capa);
            ModelState.AddModelError(string.Empty, "Não foi possível criar a playlist. Tente novamente.");
            return View(model);
        }

        TempData["Sucesso"] = "Playlist criada.";
        return RedirectToAction(nameof(Detalhes), new { id = playlist.IdPlaylist });
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var playlist = await Proprias.AsNoTracking().SingleOrDefaultAsync(p => p.IdPlaylist == id);
        if (playlist == null) return NotFound();

        return View(new EditarPlaylistViewModel
        {
            IdPlaylist = id,
            Nome = playlist.Nome,
            CapaAtual = _fotos.Disponivel(playlist.CaminhoImagem)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Editar([FromRoute] int id, EditarPlaylistViewModel model)
    {
        var consulta = Proprias.Where(p => p.IdPlaylist == id);
        var playlist = await consulta.AsNoTracking().SingleOrDefaultAsync();
        if (playlist == null) return NotFound();

        model.IdPlaylist = id;
        model.CapaAtual = _fotos.Disponivel(playlist.CaminhoImagem);
        if (!ModelState.IsValid) return View(model);

        var capa = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            var nome = model.Nome.Trim();
            var atualizadas = await consulta.Where(p => p.CaminhoImagem == playlist.CaminhoImagem)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.Nome, nome)
                    .SetProperty(x => x.CaminhoImagem, capa ?? playlist.CaminhoImagem));
            if (atualizadas == 0)
            {
                _fotos.Remover(capa);
                if (!await consulta.AnyAsync()) return NotFound();
                ModelState.AddModelError(string.Empty, "A capa mudou em outra edição. Abra a playlist e tente novamente.");
                return View(model);
            }
        }
        catch (SqlException)
        {
            _fotos.Remover(capa);
            ModelState.AddModelError(string.Empty, "Não foi possível salvar a playlist. Tente novamente.");
            return View(model);
        }

        if (capa != null) _fotos.Remover(playlist.CaminhoImagem);
        TempData["Sucesso"] = "Playlist atualizada.";
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Excluir([FromRoute] int id)
    {
        try
        {
            await using var transacao = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var playlist = await Proprias.SingleOrDefaultAsync(p => p.IdPlaylist == id);
            if (playlist == null) return NotFound();

            await context.Playlist_Musica.Where(v => v.IdPlaylist == id).ExecuteDeleteAsync();
            context.Playlist.Remove(playlist);
            await context.SaveChangesAsync();
            await transacao.CommitAsync();
            _fotos.Remover(playlist.CaminhoImagem);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            TempData["Erro"] = "Não foi possível excluir a playlist. Tente novamente.";
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        TempData["Sucesso"] = "Playlist excluída.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AdicionarMusicas(int id, string? busca, int pagina = 1)
    {
        var playlist = await Proprias.AsNoTracking().Where(p => p.IdPlaylist == id)
            .Select(p => new { p.Nome }).SingleOrDefaultAsync();
        if (playlist == null) return NotFound();
        if (pagina is < 1 or > int.MaxValue / TamanhoPagina) return BadRequest();

        busca = busca?.Trim();
        var consulta = MusicasDoCatalogo();
        if (!string.IsNullOrEmpty(busca))
        {
            consulta = consulta.Where(m => m.Nome.Contains(busca) || m.IdArtistaNavigation.Nome.Contains(busca)
                || (m.IdAlbumNavigation != null && m.IdAlbumNavigation.Titulo.Contains(busca)));
        }

        var musicas = await consulta.OrderBy(m => m.Nome).ThenBy(m => m.IdMusica)
            .Skip((pagina - 1) * TamanhoPagina).Take(TamanhoPagina + 1).ToListAsync();
        bool temProxima = musicas.Count > TamanhoPagina;
        if (temProxima) musicas.RemoveAt(TamanhoPagina);
        var ids = musicas.Select(m => m.IdMusica).ToArray();
        var adicionadas = await context.Playlist_Musica.AsNoTracking()
            .Where(v => v.IdPlaylist == id && ids.Contains(v.IdMusica))
            .Select(v => v.IdMusica).ToListAsync();

        return View(new CatalogoPlaylistViewModel(id, playlist.Nome, musicas,
            adicionadas.ToHashSet(), await CurtidasDasMusicas(ids), busca, pagina, temProxima));
    }

    [HttpGet]
    public async Task<IActionResult> Escolher(int id)
    {
        var musica = await MusicasDoCatalogo().SingleOrDefaultAsync(m => m.IdMusica == id);
        if (musica == null) return NotFound();

        var playlists = await Resumos(Proprias.AsNoTracking()).ToListAsync();
        var vinculos = await context.Playlist_Musica.AsNoTracking()
            .Where(v => v.IdMusica == id && v.IdPlaylistNavigation.IdUsuario == IdUsuario)
            .Select(v => v.IdPlaylist).ToListAsync();
        if (AceitaJson)
        {
            var adicionadas = vinculos.ToHashSet();
            return Json(playlists.Select(p => new { id = p.IdPlaylist, p.Nome, adicionada = adicionadas.Contains(p.IdPlaylist) }));
        }
        return View(new EscolherPlaylistViewModel(musica, playlists, vinculos.ToHashSet()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adicionar([FromForm] int idPlaylist, [FromForm] int idMusica,
        [FromForm] bool viaCatalogo, [FromForm] string? busca, [FromForm] int pagina = 1)
    {
        if (!ModelState.IsValid || idPlaylist <= 0 || idMusica <= 0) return BadRequest();
        var retorno = viaCatalogo
            ? RedirectToAction("Musica", "Home", new { id = idMusica })
            : RedirectToAction(nameof(AdicionarMusicas), new { id = idPlaylist, busca, pagina });

        try
        {
            await using var transacao = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var playlist = await Proprias.SingleOrDefaultAsync(p => p.IdPlaylist == idPlaylist);
            if (playlist == null || !await context.Musica.AnyAsync(m => m.IdMusica == idMusica))
                return NotFound();

            var vinculos = context.Playlist_Musica.Where(v => v.IdPlaylist == idPlaylist);
            if (await vinculos.AnyAsync(v => v.IdMusica == idMusica))
            {
                if (AceitaJson) return Json(new { mensagem = "Esta música já está na playlist." });
                TempData["Sucesso"] = "Esta música já está na playlist.";
                return retorno;
            }

            context.Playlist_Musica.Add(new Playlist_Musica { IdPlaylist = idPlaylist, IdMusica = idMusica });
            await context.SaveChangesAsync();
            await TotaisCatalogo.RecalcularPlaylistAsync(context, idPlaylist);
            await transacao.CommitAsync();
            if (AceitaJson) return Json(new { mensagem = "Música adicionada à playlist." });
            TempData["Sucesso"] = "Música adicionada à playlist.";
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            if (AceitaJson) return Json(new { mensagem = "Esta música já está na playlist." });
            TempData["Sucesso"] = "Esta música já está na playlist.";
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            if (AceitaJson) return Conflict(new { mensagem = "Não foi possível adicionar a música. Tente novamente." });
            TempData["Erro"] = "Não foi possível adicionar a música. Tente novamente.";
        }

        return retorno;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoverMusica([FromRoute] int id, [FromForm] int idMusica)
    {
        if (!ModelState.IsValid || idMusica <= 0) return BadRequest();

        try
        {
            await using var transacao = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var playlist = await Proprias.SingleOrDefaultAsync(p => p.IdPlaylist == id);
            if (playlist == null) return NotFound();

            var vinculos = context.Playlist_Musica.Where(v => v.IdPlaylist == id);
            if (await vinculos.Where(v => v.IdMusica == idMusica).ExecuteDeleteAsync() == 0)
                return NotFound();

            await TotaisCatalogo.RecalcularPlaylistAsync(context, id);
            var duracoes = AceitaJson
                ? await vinculos.Select(v => v.IdMusicaNavigation.Duracao_msc).ToListAsync()
                : null;
            await transacao.CommitAsync();
            if (duracoes != null)
                return Json(new { mensagem = "Música removida da playlist.", resumo = ResumoMusicas.Criar(duracoes) });
            TempData["Sucesso"] = "Música removida da playlist.";
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            if (AceitaJson) return Conflict(new { mensagem = "Não foi possível remover a música. Tente novamente." });
            TempData["Erro"] = "Não foi possível remover a música. Tente novamente.";
        }
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    private IQueryable<Musica> MusicasDoCatalogo() => context.Musica.AsNoTracking()
        .Include(m => m.IdArtistaNavigation).Include(m => m.IdAlbumNavigation);

    private async Task<HashSet<int>> CurtidasDasMusicas(int[] ids)
    {
        if (ids.Length == 0) return [];
        var curtidas = await context.Favorito.AsNoTracking()
            .Where(f => f.IdUsuario == IdUsuario && ids.Contains(f.IdMusica))
            .Select(f => f.IdMusica).ToListAsync();
        return curtidas.ToHashSet();
    }

    private static IQueryable<ResumoPlaylist> Resumos(IQueryable<Playlist> consulta) =>
        consulta.OrderBy(p => p.Nome).ThenBy(p => p.IdPlaylist)
            .Select(p => new ResumoPlaylist(p.IdPlaylist, p.Nome, p.CaminhoImagem, p.Playlist_Musica.Count()));
}
