using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Administrador")]
public class ArtistaController : Controller
{
    private readonly AppDbContext _context;
    private readonly FotosCatalogo _fotos;

    public ArtistaController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _fotos = new FotosCatalogo(environment, "imgs/artistas/");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca)
    {
        busca = busca?.Trim();
        ViewBag.Busca = busca;
        var consulta = _context.Artista.AsNoTracking();
        if (!string.IsNullOrEmpty(busca))
            consulta = consulta.Where(a => a.Nome.Contains(busca));

        var artistas = await consulta.OrderBy(a => a.Nome).ThenBy(a => a.IdArtista).ToListAsync();
        foreach (var artista in artistas)
            artista.CaminhoImagem = _fotos.Disponivel(artista.CaminhoImagem);

        return View(artistas);
    }

    [HttpGet]
    public async Task<IActionResult> Gerenciar(int id)
    {
        var artista = await _context.Artista.AsNoTracking().FirstOrDefaultAsync(a => a.IdArtista == id);
        if (artista == null) return NotFound();

        artista.CaminhoImagem = _fotos.Disponivel(artista.CaminhoImagem);
        return View(artista);
    }

    [HttpGet]
    public IActionResult Cadastrar() => View(new CadastrarArtistaViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Cadastrar(CadastrarArtistaViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var artista = new Artista
        {
            Nome = model.Nome.Trim(),
            OuvindoAgora = model.OuvindoAgora ?? 0,
            Populares = model.Populares?.Trim(),
            Discografia = model.Discografia?.Trim()
        };

        artista.CaminhoImagem = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            _context.Artista.Add(artista);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _fotos.Remover(artista.CaminhoImagem);
            ModelState.AddModelError(string.Empty, "Não foi possível cadastrar o artista. Tente novamente.");
            return View(model);
        }

        TempData["Sucesso"] = "Artista cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var artista = await _context.Artista.AsNoTracking().FirstOrDefaultAsync(a => a.IdArtista == id);
        if (artista == null) return NotFound();

        return View(new EditarArtistaViewModel
        {
            IdArtista = artista.IdArtista,
            Nome = artista.Nome,
            OuvindoAgora = artista.OuvindoAgora > 0 ? artista.OuvindoAgora : null,
            Populares = artista.Populares,
            Discografia = artista.Discografia,
            CaminhoImagem = _fotos.Disponivel(artista.CaminhoImagem)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Editar([FromRoute] int id, EditarArtistaViewModel model)
    {
        var artista = await _context.Artista.AsNoTracking().FirstOrDefaultAsync(a => a.IdArtista == id);
        if (artista == null) return NotFound();

        model.IdArtista = id;
        model.CaminhoImagem = _fotos.Disponivel(artista.CaminhoImagem);
        if (!ModelState.IsValid) return View(model);

        var fotoNova = await _fotos.Receber(model.Foto, ModelState);
        if (!ModelState.IsValid) return View(model);

        try
        {
            // A condição evita substituir ou apagar a foto de outra edição simultânea.
            int atualizados = await _context.Artista
                .Where(a => a.IdArtista == id && a.CaminhoImagem == artista.CaminhoImagem)
                .ExecuteUpdateAsync(campos => campos
                    .SetProperty(a => a.Nome, model.Nome.Trim())
                    .SetProperty(a => a.OuvindoAgora, model.OuvindoAgora ?? 0)
                    .SetProperty(a => a.Populares, model.Populares == null ? null : model.Populares.Trim())
                    .SetProperty(a => a.Discografia, model.Discografia == null ? null : model.Discografia.Trim())
                    .SetProperty(a => a.CaminhoImagem, fotoNova ?? artista.CaminhoImagem));

            if (atualizados == 0)
            {
                _fotos.Remover(fotoNova);
                TempData["Erro"] = "O artista foi alterado ou excluído enquanto você editava. Consulte a listagem.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (SqlException)
        {
            _fotos.Remover(fotoNova);
            ModelState.AddModelError(string.Empty, "Não foi possível salvar as alterações. Tente novamente.");
            return View(model);
        }

        if (fotoNova != null) _fotos.Remover(artista.CaminhoImagem);
        TempData["Sucesso"] = "Artista atualizado com sucesso.";
        return RedirectToAction(nameof(Gerenciar), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Excluir([FromRoute] int id)
    {
        try
        {
            var consulta = _context.Artista.Where(a => a.IdArtista == id);
            var artista = await consulta.AsNoTracking().FirstOrDefaultAsync();
            if (artista == null) return NotFound();

            // A verificação faz parte do DELETE. As chaves estrangeiras também protegem os vínculos.
            int excluidos = await consulta
                .Where(a => !a.Album.Any() && !a.Musica.Any() && a.CaminhoImagem == artista.CaminhoImagem)
                .ExecuteDeleteAsync();

            if (excluidos == 0)
            {
                var atual = await consulta.Select(a => new { PossuiVinculos = a.Album.Any() || a.Musica.Any() })
                    .FirstOrDefaultAsync();
                if (atual == null) return NotFound();

                TempData["Erro"] = atual.PossuiVinculos
                    ? "Não é possível excluir um artista com álbuns ou músicas vinculados."
                    : "O artista foi alterado enquanto você o gerenciava. Confira os dados e tente novamente.";
                return RedirectToAction(nameof(Gerenciar), new { id });
            }

            _fotos.Remover(artista.CaminhoImagem);
            TempData["Sucesso"] = "Artista excluído com sucesso.";
            return RedirectToAction(nameof(Index));
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            TempData["Erro"] = "Não é possível excluir um artista com registros vinculados.";
        }
        catch (SqlException)
        {
            TempData["Erro"] = "Não foi possível excluir o artista. Tente novamente.";
        }

        return RedirectToAction(nameof(Gerenciar), new { id });
    }
}
