
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers
{
    public class MusicasController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public MusicasController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new MusicasIndexViewModel();

            viewModel.Musicas = await _context.Musica
                .Include(m => m.IdArtistaNavigation)
                .Include(m => m.IdAlbumNavigation)
                .Include(m => m.Musica_Genero)
                    .ThenInclude(mg => mg.IdGeneroNavigation)
                .ToListAsync();

            viewModel.Generos = await _context.Genero
                .OrderBy(g => g.Nome)
                .ToListAsync();

            return View(viewModel);
        }

        private async Task CarregarListas(CadastrarMusicaViewModel viewModel)
        {
            viewModel.Artistas = await _context.Artista
                .OrderBy(a => a.Nome)
                .ToListAsync();

            viewModel.Albuns = await _context.Album
                .OrderBy(a => a.Titulo)
                .ToListAsync();

            viewModel.Generos = await _context.Genero
                .OrderBy(g => g.Nome)
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Cadastrar()
        {
            var viewModel = new CadastrarMusicaViewModel();

            await CarregarListas(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cadastrar(CadastrarMusicaViewModel viewModel)
        {
            viewModel.GenerosSelecionados ??= Array.Empty<int>();

            bool artistaExiste = await _context.Artista
                .AnyAsync(a => a.IdArtista == viewModel.IdArtista);

            if (!artistaExiste)
            {
                ModelState.AddModelError("IdArtista", "Artista não encontrado.");
            }

            if (viewModel.IdAlbum.HasValue)
            {
                bool albumExiste = await _context.Album
                    .AnyAsync(a => a.IdAlbum == viewModel.IdAlbum
                        && a.IdArtista == viewModel.IdArtista);

                if (!albumExiste)
                {
                    ModelState.AddModelError("IdAlbum", "Álbum inválido para o artista selecionado.");
                }
            }

            var generosExistentes = await _context.Genero
                .Where(g => viewModel.GenerosSelecionados.Contains(g.IdGenero))
                .Select(g => g.IdGenero)
                .ToListAsync();

            if (generosExistentes.Count != viewModel.GenerosSelecionados.Distinct().Count())
            {
                ModelState.AddModelError("GenerosSelecionados", "Um ou mais gêneros não foram encontrados.");
            }

            string extensao = "";

            if (viewModel.ArquivoImagem != null)
            {
                extensao = Path.GetExtension(viewModel.ArquivoImagem.FileName).ToLowerInvariant();

                string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

                if (!extensoesPermitidas.Contains(extensao) ||
                    !viewModel.ArquivoImagem.ContentType.StartsWith("image/") ||
                    viewModel.ArquivoImagem.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("ArquivoImagem", "Selecione uma imagem JPG, PNG ou WEBP de até 5 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            string? caminhoImagem = null;

            if (viewModel.ArquivoImagem != null)
            {
                string pastaImagens = Path.Combine(
                    _environment.WebRootPath,
                    "imgs",
                    "musicas"
                );

                Directory.CreateDirectory(pastaImagens);

                string nomeArquivo = Guid.NewGuid().ToString() + extensao;

                string caminhoCompleto = Path.Combine(
                    pastaImagens,
                    nomeArquivo
                );

                using (var stream = new FileStream(caminhoCompleto, FileMode.Create))
                {
                    await viewModel.ArquivoImagem.CopyToAsync(stream);
                }

                caminhoImagem = "/imgs/musicas/" + nomeArquivo;
            }

            var musica = new Musica
            {
                Nome = viewModel.Nome,
                IdArtista = viewModel.IdArtista!.Value,
                IdAlbum = viewModel.IdAlbum,
                Numero_faixa = viewModel.Numero_faixa,
                Duracao_msc = viewModel.Duracao_msc,
                Producao = viewModel.Producao,
                Idioma = viewModel.Idioma,
                CaminhoImagem = caminhoImagem
            };

            _context.Musica.Add(musica);

            await _context.SaveChangesAsync();

            foreach (var idGenero in viewModel.GenerosSelecionados.Distinct())
            {
                var musicaGenero = new Musica_Genero
                {
                    IdMusica = musica.IdMusica,
                    IdGenero = idGenero
                };

                _context.Musica_Genero.Add(musicaGenero);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
