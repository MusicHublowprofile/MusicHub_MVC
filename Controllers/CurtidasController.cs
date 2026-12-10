using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Cliente")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class CurtidasController(AppDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idCliente))
            return Forbid();

        var curtidas = await context.Favorito.AsNoTracking()
            .Where(f => f.IdCliente == idCliente)
            .OrderByDescending(f => f.DataFavorito).ThenByDescending(f => f.IdFavorito)
            .Select(f => new CurtidaViewModel(
                f.IdMusica,
                f.IdMusicaNavigation.Nome,
                f.IdMusicaNavigation.IdArtistaNavigation.Nome,
                f.IdMusicaNavigation.IdAlbumNavigation == null ? null : f.IdMusicaNavigation.IdAlbumNavigation.Titulo,
                f.IdMusicaNavigation.CaminhoImagem,
                f.IdMusicaNavigation.IdAlbumNavigation == null ? null : f.IdMusicaNavigation.IdAlbumNavigation.CaminhoImagem,
                f.IdMusicaNavigation.Duracao_msc))
            .ToListAsync(cancellationToken);
        return View(curtidas);
    }

    [HttpGet]
    public async Task<IActionResult> Estado(int id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idCliente))
            return Forbid();

        var estado = await context.Musica.AsNoTracking().Where(m => m.IdMusica == id)
            .Select(m => new { curtida = m.Favorito.Any(f => f.IdCliente == idCliente) })
            .SingleOrDefaultAsync(cancellationToken);
        if (estado == null)
            return NotFound();

        return Json(estado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Definir(
        [FromForm] int idMusica, [FromForm] bool? curtida, [FromForm] string? retorno, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idCliente))
            return Forbid();

        if (!ModelState.IsValid || idMusica <= 0 || curtida is null)
            return BadRequest();

        if (!await MusicaExiste(idMusica, cancellationToken))
            return NotFound();

        var favoritos = context.Favorito.Where(f => f.IdCliente == idCliente && f.IdMusica == idMusica);
        if (curtida.Value)
        {
            if (!await favoritos.AnyAsync(cancellationToken))
            {
                context.Favorito.Add(new Favorito { IdCliente = idCliente, IdMusica = idMusica });
                try
                {
                    await context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
                {
                    // Uma requisição concorrente pode ter gravado a mesma curtida.
                    if (!await favoritos.AnyAsync(cancellationToken))
                        throw;
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
                {
                    if (!await MusicaExiste(idMusica, cancellationToken))
                        return NotFound();

                    throw;
                }
            }
        }
        else
        {
            await favoritos.ExecuteDeleteAsync(cancellationToken);
        }

        if (Request.GetTypedHeaders().Accept?.Any(tipo => tipo.MediaType.Value == "application/json") == true)
            return Json(new { curtida = curtida.Value });

        return Url.IsLocalUrl(retorno) ? LocalRedirect(retorno) : RedirectToAction(nameof(Index));
    }

    private Task<bool> MusicaExiste(int id, CancellationToken cancellationToken) =>
        context.Musica.AnyAsync(m => m.IdMusica == id, cancellationToken);
}
