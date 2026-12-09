using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers;

[Authorize(Roles = "Administrador")]
public class ArtistaController : Controller
{
    private const string PastaFotos = "imgs/artistas/";
    private const int TamanhoMaximoFoto = 5 * 1024 * 1024;
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ArtistaController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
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
            artista.CaminhoImagem = FotoDisponivel(artista.CaminhoImagem);

        return View(artistas);
    }

    [HttpGet]
    public async Task<IActionResult> Gerenciar(int id)
    {
        var artista = await _context.Artista.AsNoTracking().FirstOrDefaultAsync(a => a.IdArtista == id);
        if (artista == null) return NotFound();

        artista.CaminhoImagem = FotoDisponivel(artista.CaminhoImagem);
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

        artista.CaminhoImagem = await ReceberFoto(model.Foto);
        if (!ModelState.IsValid) return View(model);

        try
        {
            _context.Artista.Add(artista);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            RemoverFoto(artista.CaminhoImagem);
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
            CaminhoImagem = FotoDisponivel(artista.CaminhoImagem)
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
        model.CaminhoImagem = FotoDisponivel(artista.CaminhoImagem);
        if (!ModelState.IsValid) return View(model);

        var fotoNova = await ReceberFoto(model.Foto);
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
                RemoverFoto(fotoNova);
                TempData["Erro"] = "O artista foi alterado ou excluído enquanto você editava. Consulte a listagem.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (SqlException)
        {
            RemoverFoto(fotoNova);
            ModelState.AddModelError(string.Empty, "Não foi possível salvar as alterações. Tente novamente.");
            return View(model);
        }

        if (fotoNova != null) RemoverFoto(artista.CaminhoImagem);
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

            RemoverFoto(artista.CaminhoImagem);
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

    private string? FotoDisponivel(string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return null;
        var relativo = Uri.UnescapeDataString(caminho.Trim().TrimStart('~', '/'));
        var arquivo = _environment.WebRootFileProvider.GetFileInfo(relativo);
        if (!arquivo.Exists || arquivo.IsDirectory) return null;

        return "~/" + string.Join('/', relativo.Split('/').Select(Uri.EscapeDataString));
    }

    private async Task<string?> ReceberFoto(IFormFile? foto)
    {
        if (foto == null) return null;
        if (foto.Length < 12 || foto.Length > TamanhoMaximoFoto)
        {
            ModelState.AddModelError(nameof(CadastrarArtistaViewModel.Foto), "Envie uma imagem válida de até 5 MB.");
            return null;
        }

        string? caminho = null;
        try
        {
            var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
            using var origem = foto.OpenReadStream();
            byte[] cabecalho = new byte[12];
            await origem.ReadExactlyAsync(cabecalho);
            bool valida = extensao switch
            {
                ".jpg" or ".jpeg" => cabecalho[0] == 0xFF && cabecalho[1] == 0xD8 && cabecalho[2] == 0xFF,
                ".png" => cabecalho.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                ".webp" => cabecalho.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                    && cabecalho.AsSpan(8, 4).SequenceEqual("WEBP"u8),
                _ => false
            };
            if (!valida)
            {
                ModelState.AddModelError(nameof(CadastrarArtistaViewModel.Foto), "Selecione uma imagem JPG, PNG ou WebP válida.");
                return null;
            }

            Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, PastaFotos));
            caminho = PastaFotos + Guid.NewGuid().ToString("N") + extensao;
            using var destino = new FileStream(Path.Combine(_environment.WebRootPath, caminho), FileMode.CreateNew);
            await destino.WriteAsync(cabecalho);
            await origem.CopyToAsync(destino);
            return caminho;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RemoverFoto(caminho);
            ModelState.AddModelError(nameof(CadastrarArtistaViewModel.Foto), "Não foi possível salvar a imagem.");
            return null;
        }
    }

    private void RemoverFoto(string? caminho)
    {
        if (caminho == null || !caminho.StartsWith(PastaFotos, StringComparison.Ordinal)) return;
        var nome = caminho[PastaFotos.Length..];
        if (nome != Path.GetFileName(nome) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(nome), "N", out _))
            return;

        try { System.IO.File.Delete(Path.Combine(_environment.WebRootPath, caminho)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
