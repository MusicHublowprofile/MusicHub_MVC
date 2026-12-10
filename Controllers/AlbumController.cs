using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Administrador")]
public class AlbumController : Controller
{
    private const string AvisoArtistaVinculado = "Para alterar o artista, o álbum precisa estar sem músicas vinculadas.";
    private readonly AppDbContext _context;
    private readonly FotosCatalogo _fotos;

    public AlbumController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _fotos = new FotosCatalogo(environment, "imgs/albuns/");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? artistaId)
    {
        busca = busca?.Trim();
        ViewBag.Busca = busca;
        ViewBag.ArtistaId = artistaId;
        ViewBag.Artistas = await ListarArtistas();

        var consulta = _context.Album.AsNoTracking().Include(a => a.IdArtistaNavigation).AsQueryable();
        if (!string.IsNullOrEmpty(busca))
            consulta = consulta.Where(a => a.Titulo.Contains(busca) || a.IdArtistaNavigation.Nome.Contains(busca));
        if (artistaId.HasValue)
            consulta = consulta.Where(a => a.IdArtista == artistaId.Value);

        var albuns = await consulta.OrderBy(a => a.Titulo).ThenBy(a => a.IdAlbum).ToListAsync();
        foreach (var album in albuns)
            album.CaminhoImagem = _fotos.Disponivel(album.CaminhoImagem);

        return View(albuns);
    }

    [HttpGet]
    public async Task<IActionResult> Gerenciar(int id)
    {
        var album = await _context.Album.AsNoTracking()
            .Include(a => a.IdArtistaNavigation)
            .Include(a => a.Musica.OrderBy(m => m.Numero_faixa == null || m.Numero_faixa < 1)
                .ThenBy(m => m.Numero_faixa).ThenBy(m => m.Nome).ThenBy(m => m.IdMusica))
            .FirstOrDefaultAsync(a => a.IdAlbum == id);
        if (album == null) return NotFound();

        album.CaminhoImagem = _fotos.Disponivel(album.CaminhoImagem);
        return View(album);
    }

    [HttpGet]
    public Task<IActionResult> Cadastrar() => Formulario(new CadastrarAlbumViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Cadastrar(CadastrarAlbumViewModel model)
    {
        await ValidarArtista(model);
        if (!ModelState.IsValid) return await Formulario(model);

        var capa = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return await Formulario(model);

        var album = new Album
        {
            Titulo = model.Titulo.Trim(),
            IdArtista = model.IdArtista!.Value,
            CaminhoImagem = capa
        };

        try
        {
            _context.Album.Add(album);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _fotos.Remover(capa);
            if (ex.InnerException is SqlException { Number: 547 })
                ModelState.AddModelError(nameof(model.IdArtista), "O artista selecionado não está mais disponível.");
            else
                ModelState.AddModelError(string.Empty, "Não foi possível cadastrar o álbum. Tente novamente.");

            return await Formulario(model);
        }

        TempData["Sucesso"] = "Álbum cadastrado com sucesso.";
        return RedirectToAction(nameof(Gerenciar), new { id = album.IdAlbum });
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var album = await BuscarParaEdicao(id);
        if (album == null) return NotFound();

        return await Formulario(new EditarAlbumViewModel
        {
            IdAlbum = id,
            IdArtista = album.IdArtista,
            Titulo = album.Titulo,
            CaminhoImagem = _fotos.Disponivel(album.CaminhoImagem),
            ArtistaVinculado = album.ArtistaVinculado
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Editar([FromRoute] int id, EditarAlbumViewModel model)
    {
        var album = await BuscarParaEdicao(id);
        if (album == null) return NotFound();

        model.IdAlbum = id;
        model.CaminhoImagem = _fotos.Disponivel(album.CaminhoImagem);
        model.ArtistaVinculado = album.ArtistaVinculado;
        if (model.ArtistaVinculado != null && model.IdArtista != album.IdArtista)
        {
            model.IdArtista = album.IdArtista;
            ModelState.AddModelError(nameof(model.IdArtista), AvisoArtistaVinculado);
        }

        await ValidarArtista(model);
        if (!ModelState.IsValid) return await Formulario(model);

        var capaNova = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return await Formulario(model);

        int idArtista = model.IdArtista!.Value;
        bool mudouArtista = idArtista != album.IdArtista;
        try
        {
            // A atualização confere novamente os vínculos e os dados que podem mudar durante a edição.
            int atualizados = await _context.Album
                .Where(a => a.IdAlbum == id && a.IdArtista == album.IdArtista
                    && a.CaminhoImagem == album.CaminhoImagem && (!mudouArtista || !a.Musica.Any()))
                .ExecuteUpdateAsync(campos => campos
                    .SetProperty(a => a.Titulo, model.Titulo.Trim())
                    .SetProperty(a => a.IdArtista, idArtista)
                    .SetProperty(a => a.CaminhoImagem, capaNova ?? album.CaminhoImagem));

            if (atualizados == 0)
            {
                _fotos.Remover(capaNova);
                var atual = await BuscarParaEdicao(id);
                if (atual == null) return NotFound();

                TempData["Erro"] = mudouArtista && atual.ArtistaVinculado != null
                    ? AvisoArtistaVinculado
                    : "O álbum foi alterado em outra edição. Confira os dados antes de editar novamente.";
                return RedirectToAction(nameof(Gerenciar), new { id });
            }
        }
        catch (SqlException ex)
        {
            _fotos.Remover(capaNova);
            if (ex.Number == 547)
                ModelState.AddModelError(nameof(model.IdArtista), "O artista selecionado não está mais disponível.");
            else
                ModelState.AddModelError(string.Empty, "Não foi possível atualizar o álbum. Tente novamente.");

            return await Formulario(model);
        }

        if (capaNova != null) _fotos.Remover(album.CaminhoImagem);
        TempData["Sucesso"] = "Álbum atualizado com sucesso.";
        return RedirectToAction(nameof(Gerenciar), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Excluir([FromRoute] int id)
    {
        const string aviso = "Não é possível excluir um álbum com músicas vinculadas.";
        try
        {
            var consulta = _context.Album.Where(a => a.IdAlbum == id);
            var album = await consulta.AsNoTracking().FirstOrDefaultAsync();
            if (album == null) return NotFound();

            int excluidos = await consulta
                .Where(a => !a.Musica.Any() && a.CaminhoImagem == album.CaminhoImagem)
                .ExecuteDeleteAsync();
            if (excluidos == 0)
            {
                var atual = await BuscarParaEdicao(id);
                if (atual == null) return NotFound();

                TempData["Erro"] = atual.ArtistaVinculado != null
                    ? aviso
                    : "O álbum foi alterado em outra edição. Confira os dados e tente novamente.";
                return RedirectToAction(nameof(Gerenciar), new { id });
            }

            _fotos.Remover(album.CaminhoImagem);
            TempData["Sucesso"] = "Álbum excluído com sucesso.";
            return RedirectToAction(nameof(Index));
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            TempData["Erro"] = aviso;
        }
        catch (SqlException)
        {
            TempData["Erro"] = "Não foi possível excluir o álbum. Tente novamente.";
        }

        return RedirectToAction(nameof(Gerenciar), new { id });
    }

    private Task<EditarAlbumViewModel?> BuscarParaEdicao(int id) => _context.Album.AsNoTracking()
        .Where(a => a.IdAlbum == id)
        .Select(a => new EditarAlbumViewModel
        {
            IdArtista = a.IdArtista,
            Titulo = a.Titulo,
            CaminhoImagem = a.CaminhoImagem,
            ArtistaVinculado = a.Musica.Any() ? a.IdArtistaNavigation.Nome : null
        })
        .FirstOrDefaultAsync();

    private async Task ValidarArtista(CadastrarAlbumViewModel model)
    {
        if (model.IdArtista is > 0 && !await _context.Artista.AnyAsync(a => a.IdArtista == model.IdArtista))
            ModelState.AddModelError(nameof(model.IdArtista), "O artista selecionado não existe.");
    }

    private Task<List<SelectListItem>> ListarArtistas() => _context.Artista.AsNoTracking()
        .OrderBy(a => a.Nome).ThenBy(a => a.IdArtista)
        .Select(a => new SelectListItem { Value = a.IdArtista.ToString(), Text = a.Nome })
        .ToListAsync();

    private async Task<IActionResult> Formulario(CadastrarAlbumViewModel model)
    {
        model.Artistas = await ListarArtistas();
        return View(model);
    }
}
