using System.Diagnostics;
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
    public async Task<IActionResult> Index(string? busca)
    {
        var model = new HomeViewModel { Busca = busca?.Trim() };
        if (User.IsInRole("Administrador"))
        {
            model.TotalUsuarios = await _context.Usuario.CountAsync(u => !u.Excluido);
            model.TotalArtistas = await _context.Artista.CountAsync();
            model.TotalAlbuns = await _context.Album.CountAsync();
            model.TotalMusicas = await _context.Musica.CountAsync();
        }
        else
        {
            var artistas = _context.Artista.AsNoTracking().AsQueryable();
            var albuns = _context.Album.AsNoTracking().Include(a => a.IdArtistaNavigation).AsQueryable();
            var musicas = _context.Musica.AsNoTracking().Include(m => m.IdArtistaNavigation)
                .Include(m => m.IdAlbumNavigation).AsQueryable();
            artistas = artistas.OrderByDescending(a => a.OuvindoAgora).ThenBy(a => a.Nome).ThenBy(a => a.IdArtista);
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
                albuns = albuns.Take(4);
                musicas = musicas.Take(4);
            }

            model.Artistas = await artistas.ToListAsync();
            model.Albuns = await albuns.ToListAsync();
            model.Musicas = await musicas.ToListAsync();
        }
        return View(model);
    }

    public IActionResult Privacy() => View();

    public IActionResult Sobre() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
