using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    public HomeController(AppDbContext context) { _context = context; }

    [Authorize(Roles = "Administrador,Cliente")]
    [HttpGet]
    public async Task<IActionResult> Index(string? busca, CancellationToken cancellationToken)
    {
        var model = new HomeViewModel { Busca = busca?.Trim() };
        var artistas = _context.Artista.AsNoTracking().AsQueryable();
        var albuns = _context.Album.AsNoTracking().Include(a => a.IdArtistaNavigation).AsQueryable();
        var musicas = _context.Musica.AsNoTracking().Include(m => m.IdArtistaNavigation)
            .Include(m => m.IdAlbumNavigation).AsQueryable();
        artistas = artistas.OrderBy(a => a.Nome).ThenBy(a => a.IdArtista);
        albuns = albuns.OrderByDescending(a => a.IdAlbum);
        musicas = musicas.OrderByDescending(m => m.IdMusica);

        if (!string.IsNullOrWhiteSpace(model.Busca))
        {
            var termo = model.Busca;
            artistas = artistas.Where(a => a.Nome.Contains(termo));
            albuns = albuns.Where(a => a.Titulo.Contains(termo) || a.IdArtistaNavigation.Nome.Contains(termo));
            musicas = musicas.Where(m => m.Nome.Contains(termo) || m.IdArtistaNavigation.Nome.Contains(termo));
        }
        else
        {
            artistas = artistas.Take(5);
            albuns = albuns.Take(5);
            musicas = musicas.Take(5);
        }

        model.Artistas = await artistas.ToListAsync(cancellationToken);
        model.Albuns = await albuns.ToListAsync(cancellationToken);
        model.Musicas = await musicas.ToListAsync(cancellationToken);
        model.Curtidas = await CarregarCurtidas(model.Musicas, cancellationToken);
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Artistas(int? id, string? busca, CancellationToken cancellationToken)
    {
        var artistas = _context.Artista.AsNoTracking();
        if (id == null)
        {
            busca = string.IsNullOrWhiteSpace(busca) ? null : busca.Trim();
            if (busca != null)
                artistas = artistas.Where(a => a.Nome.Contains(busca));

            var lista = await artistas.OrderBy(a => a.Nome).ThenBy(a => a.IdArtista).ToListAsync(cancellationToken);
            return View(new CatalogoArtistasViewModel(lista, null, [], [], busca));
        }

        var artista = await artistas.SingleOrDefaultAsync(a => a.IdArtista == id, cancellationToken);
        if (artista == null)
            return NotFound();

        var musicas = await _context.Musica.AsNoTracking()
            .Where(m => m.IdArtista == id)
            .Include(m => m.IdArtistaNavigation)
            .Include(m => m.IdAlbumNavigation)
            .OrderBy(m => m.Nome).ThenBy(m => m.IdMusica)
            .ToListAsync(cancellationToken);
        var curtidas = await CarregarCurtidas(musicas, cancellationToken);
        return View(new CatalogoArtistasViewModel([], artista, musicas, curtidas));
    }

    private async Task<HashSet<int>> CarregarCurtidas(IReadOnlyCollection<Musica> musicas, CancellationToken cancellationToken)
    {
        if (musicas.Count == 0 || !User.IsInRole("Cliente")
            || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idCliente))
            return [];

        var ids = musicas.Select(m => m.IdMusica).ToArray();
        var curtidas = await _context.Favorito.AsNoTracking()
            .Where(f => f.IdCliente == idCliente && ids.Contains(f.IdMusica))
            .Select(f => f.IdMusica)
            .ToListAsync(cancellationToken);
        return curtidas.ToHashSet();
    }

    public IActionResult Privacy() => View();

    public IActionResult Sobre() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
