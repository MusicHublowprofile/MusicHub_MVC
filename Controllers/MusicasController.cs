
using System.Data;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Infraestrutura;
using MusicHub_MVC.Models;
using MusicHub_MVC.ViewModels;

namespace MusicHub_MVC.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class MusicasController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly FotosCatalogo _fotos;

        public MusicasController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
            _fotos = new FotosCatalogo(environment, "imgs/musicas/");
        }


        public async Task<IActionResult> Index(string? pesquisa)
        {
            var viewModel = new MusicasIndexViewModel();

            var consulta = _context.Musica
                .Include(m => m.IdArtistaNavigation)
                .Include(m => m.IdAlbumNavigation)
                .Include(m => m.Musica_Genero)
                    .ThenInclude(mg => mg.IdGeneroNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                string termo = pesquisa.Trim().ToLower();

                consulta = consulta.Where(m =>
                    m.Nome.ToLower().Contains(termo));
            }

            viewModel.Musicas = await consulta.ToListAsync();

            viewModel.Generos = await _context.Genero
                .OrderBy(g => g.Nome)
                .ToListAsync();

            ViewBag.Pesquisa = pesquisa;

            return View(viewModel);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarGenero(string nomeGenero)
        {
            if (string.IsNullOrWhiteSpace(nomeGenero))
            {
                TempData["ErroGenero"] = "Digite o nome do gênero.";
                return RedirectToAction(nameof(Index));
            }

            nomeGenero = nomeGenero.Trim();

            bool generoExiste = await _context.Genero
                .AnyAsync(g => g.Nome == nomeGenero);

            if (generoExiste)
            {
                TempData["ErroGenero"] = "Esse gênero já está cadastrado.";
                return RedirectToAction(nameof(Index));
            }

            var genero = new Genero
            {
                Nome = nomeGenero
            };

            _context.Genero.Add(genero);

            await _context.SaveChangesAsync();

            TempData["SucessoGenero"] = "Gênero adicionado com sucesso!";

            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExcluirGenero(int idGenero)
        {
            var genero = await _context.Genero
                .FirstOrDefaultAsync(g => g.IdGenero == idGenero);

            if (genero == null)
            {
                TempData["ErroGenero"] = "Gênero não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var relacoes = await _context.Musica_Genero
                .Where(mg => mg.IdGenero == idGenero)
                .ToListAsync();

            _context.Musica_Genero.RemoveRange(relacoes);
            _context.Genero.Remove(genero);

            await _context.SaveChangesAsync();

            TempData["SucessoGenero"] = "Gênero excluído com sucesso!";

            return RedirectToAction(nameof(Index));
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

            if (!ModelState.IsValid)
            {
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            var fotoNova = await _fotos.Receber(viewModel.ArquivoImagem, ModelState);
            if (!ModelState.IsValid)
            {
                await CarregarListas(viewModel);
                return View(viewModel);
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
                CaminhoImagem = fotoNova
            };

            foreach (var idGenero in viewModel.GenerosSelecionados.Distinct())
                musica.Musica_Genero.Add(new Musica_Genero { IdGenero = idGenero });

            _context.Musica.Add(musica);
            try
            {
                await SalvarComTotaisDosAlbuns(musica, musica.IdAlbum);
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException or OverflowException)
            {
                _fotos.Remover(fotoNova);
                ModelState.AddModelError(string.Empty, "Não foi possível cadastrar a música. Tente novamente.");
                _context.ChangeTracker.Clear();
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var musica = await _context.Musica
                .Include(m => m.IdAlbumNavigation)
                .Include(m => m.Musica_Genero)
                .FirstOrDefaultAsync(m => m.IdMusica == id);

            if (musica == null)
                return NotFound();

            var viewModel = new CadastrarMusicaViewModel
            {
                IdMusica = musica.IdMusica,
                Nome = musica.Nome,
                IdArtista = musica.IdArtista,
                IdAlbum = musica.IdAlbum,
                Numero_faixa = musica.Numero_faixa,
                Duracao_msc = musica.Duracao_msc,
                Producao = musica.Producao,
                Idioma = musica.Idioma,
                CaminhoImagemAtual = FotosCatalogo.CapaMusica(_environment, musica.CaminhoImagem, musica.IdAlbumNavigation?.CaminhoImagem),
                GenerosSelecionados = musica.Musica_Genero
                    .Select(mg => mg.IdGenero)
                    .ToArray()
            };

            await CarregarListas(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(CadastrarMusicaViewModel viewModel)
        {
            viewModel.GenerosSelecionados ??= Array.Empty<int>();

            var musica = await _context.Musica
                .Include(m => m.IdAlbumNavigation)
                .Include(m => m.Musica_Genero)
                .FirstOrDefaultAsync(m => m.IdMusica == viewModel.IdMusica);

            if (musica == null)
                return NotFound();

            bool artistaExiste = await _context.Artista
                .AnyAsync(a => a.IdArtista == viewModel.IdArtista);

            if (!artistaExiste)
                ModelState.AddModelError("IdArtista", "Artista não encontrado.");

            if (viewModel.IdAlbum.HasValue)
            {
                bool albumExiste = await _context.Album.AnyAsync(a =>
                    a.IdAlbum == viewModel.IdAlbum &&
                    a.IdArtista == viewModel.IdArtista);

                if (!albumExiste)
                    ModelState.AddModelError("IdAlbum", "Álbum inválido para o artista selecionado.");
            }

            var generosExistentes = await _context.Genero
                .Where(g => viewModel.GenerosSelecionados.Contains(g.IdGenero))
                .Select(g => g.IdGenero)
                .ToListAsync();

            if (generosExistentes.Count != viewModel.GenerosSelecionados.Distinct().Count())
                ModelState.AddModelError("GenerosSelecionados", "Um ou mais gêneros não foram encontrados.");

            if (!ModelState.IsValid)
            {
                viewModel.CaminhoImagemAtual = FotosCatalogo.CapaMusica(_environment, musica.CaminhoImagem, musica.IdAlbumNavigation?.CaminhoImagem);
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            viewModel.CaminhoImagemAtual = FotosCatalogo.CapaMusica(_environment, musica.CaminhoImagem, musica.IdAlbumNavigation?.CaminhoImagem);
            var fotoNova = await _fotos.Receber(viewModel.ArquivoImagem, ModelState);
            if (!ModelState.IsValid)
            {
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            musica.Nome = viewModel.Nome;
            musica.IdArtista = viewModel.IdArtista!.Value;
            musica.IdAlbum = viewModel.IdAlbum;
            musica.Numero_faixa = viewModel.Numero_faixa;
            musica.Duracao_msc = viewModel.Duracao_msc;
            musica.Producao = viewModel.Producao;
            musica.Idioma = viewModel.Idioma;
            musica.CaminhoImagem = fotoNova ?? musica.CaminhoImagem;

            var generosAtuais = musica.Musica_Genero.Select(mg => mg.IdGenero).ToArray();
            _context.Musica_Genero.RemoveRange(musica.Musica_Genero
                .Where(mg => !viewModel.GenerosSelecionados.Contains(mg.IdGenero)));
            foreach (var idGenero in viewModel.GenerosSelecionados.Except(generosAtuais))
                musica.Musica_Genero.Add(new Musica_Genero { IdGenero = idGenero });

            try
            {
                await SalvarComTotaisDosAlbuns(musica, musica.IdAlbum);
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException or OverflowException)
            {
                _fotos.Remover(fotoNova);
                ModelState.AddModelError(string.Empty, "Não foi possível editar a música. Tente novamente.");
                _context.ChangeTracker.Clear();
                await CarregarListas(viewModel);
                return View(viewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excluir(int id)
        {
            var musica = await _context.Musica
                .Include(m => m.Musica_Genero)
                .Include(m => m.Favorito)
                .FirstOrDefaultAsync(m => m.IdMusica == id);

            if (musica == null)
                return NotFound();

            if (await _context.Playlist_Musica.AnyAsync(v => v.IdMusica == id))
                return Conflict("Retire a música das playlists vinculadas antes de excluí-la.");

            string? caminhoImagem = musica.CaminhoImagem;

            _context.Musica_Genero.RemoveRange(musica.Musica_Genero);
            _context.Favorito.RemoveRange(musica.Favorito);

            _context.Musica.Remove(musica);

            try
            {
                await SalvarComTotaisDosAlbuns(musica, null);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
            {
                return Conflict("A música possui vínculos que impedem sua exclusão.");
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException or OverflowException)
            {
                return Conflict("Não foi possível excluir a música. Tente novamente.");
            }

            if (!string.IsNullOrWhiteSpace(caminhoImagem))
            {
                string nomeArquivo = Path.GetFileName(caminhoImagem);
                string caminhoCompleto = Path.Combine(
                    _environment.WebRootPath,
                    "imgs",
                    "musicas",
                    nomeArquivo
                );

                if (System.IO.File.Exists(caminhoCompleto))
                {
                    System.IO.File.Delete(caminhoCompleto);
                }
            }

            TempData["SucessoMusica"] = "Música excluída com sucesso!";

            return RedirectToAction(nameof(Index));
        }

        private async Task SalvarComTotaisDosAlbuns(Musica musica, int? albumDestino)
        {
            await using var transacao = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            int? albumAnterior = musica.IdMusica > 0
                ? await _context.Musica.Where(m => m.IdMusica == musica.IdMusica)
                    .Select(m => m.IdAlbum).SingleOrDefaultAsync()
                : null;

            if (albumDestino is int destino && !await _context.Album
                .AnyAsync(a => a.IdAlbum == destino && a.IdArtista == musica.IdArtista))
                throw new DbUpdateConcurrencyException("O álbum não está mais disponível para o artista.");

            await _context.SaveChangesAsync();

            foreach (int id in new[] { albumAnterior, albumDestino }.OfType<int>().Distinct().Order())
            {
                var duracoes = await _context.Musica.Where(m => m.IdAlbum == id)
                    .Select(m => m.Duracao_msc ?? 0)
                    .ToListAsync();

                int quantidade = duracoes.Count;
                int duracao = duracoes.Sum();
                await _context.Album.Where(a => a.IdAlbum == id)
                    .ExecuteUpdateAsync(c => c.SetProperty(a => a.QuantidadeMusicas, quantidade)
                        .SetProperty(a => a.Duracao_album, duracao));
            }

            await transacao.CommitAsync();
        }
    }
}
