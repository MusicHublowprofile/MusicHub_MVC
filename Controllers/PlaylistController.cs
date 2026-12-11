
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;

namespace MusicHub_MVC.Controllers
{
    [Authorize(Roles = "Cliente,Administrador")]
    public class PlaylistController(AppDbContext context, IWebHostEnvironment ambiente) : Controller
    {
        private readonly AppDbContext _context = context;
        private readonly IWebHostEnvironment _ambiente = ambiente;

        private int ObterIdUsuario()
        {
            string? id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(id, out int resultado) ? resultado : 0;
        }

        private IQueryable<Playlist> ConsultaPlaylists()
        {
            return _context.Playlist
                .Include(p => p.IdUsuarioNavigation)
                .Include(p => p.Playlist_Musica)
                    .ThenInclude(pm => pm.IdMusicaNavigation);
        }

        private async Task<Playlist?> BuscarPlaylist(int id)
        {
            return await _context.Playlist
                .Include(p => p.IdUsuarioNavigation)
                .Include(p => p.Playlist_Musica)
                    .ThenInclude(pm => pm.IdMusicaNavigation)
                        .ThenInclude(m => m.IdArtistaNavigation)
                .Include(p => p.Playlist_Musica)
                    .ThenInclude(pm => pm.IdMusicaNavigation)
                        .ThenInclude(m => m.IdAlbumNavigation)
                .Include(p => p.Playlist_Musica)
                    .ThenInclude(pm => pm.IdMusicaNavigation)
                        .ThenInclude(m => m.Musica_Genero)
                            .ThenInclude(mg => mg.IdGeneroNavigation)
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);
        }

        private bool PodeAcessarPlaylist(Playlist playlist)
        {
            return playlist.IdUsuario == ObterIdUsuario();
        }

        private async Task<string?> SalvarImagem(IFormFile imagemArquivo)
        {
            if (imagemArquivo == null || imagemArquivo.Length == 0)
                return null;

            string extensao = Path.GetExtension(imagemArquivo.FileName).ToLowerInvariant();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

            if (!extensoesPermitidas.Contains(extensao))
                return null;

            string pasta = Path.Combine(_ambiente.WebRootPath, "uploads", "playlists");

            Directory.CreateDirectory(pasta);

            string nomeArquivo = Guid.NewGuid().ToString("N") + extensao;
            string caminhoCompleto = Path.Combine(pasta, nomeArquivo);

            using (var arquivo = new FileStream(caminhoCompleto, FileMode.Create))
            {
                await imagemArquivo.CopyToAsync(arquivo);
            }

            return "/uploads/playlists/" + nomeArquivo;
        }

        public async Task<IActionResult> Index()
        {
            int idUsuario = ObterIdUsuario();

            var playlists = await ConsultaPlaylists()
                .Where(p => p.IdUsuario == idUsuario)
                .OrderBy(p => p.Nome)
                .ToListAsync();

            return View(playlists);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> TodasPlaylists()
        {
            var playlists = await ConsultaPlaylists()
                .OrderBy(p => p.Nome)
                .ToListAsync();

            return View(playlists);
        }

        public async Task<IActionResult> Detalhes(int id)
        {
            var playlist = await BuscarPlaylist(id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            return View(playlist);
        }

        [HttpGet]
        public IActionResult Criar()
        {
            return View(new Playlist());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Criar(Playlist playlist, IFormFile? imagemArquivo)
        {
            playlist.IdUsuario = ObterIdUsuario();

            ModelState.Remove("IdUsuarioNavigation");
            ModelState.Remove("Playlist_Musica");

            if (imagemArquivo != null && imagemArquivo.Length > 0)
            {
                string extensao = Path.GetExtension(imagemArquivo.FileName).ToLowerInvariant();

                string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

                if (!extensoesPermitidas.Contains(extensao))
                {
                    ModelState.AddModelError("imagemArquivo", "Selecione uma imagem JPG, JPEG, PNG, GIF ou WEBP.");
                }
                else if (imagemArquivo.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("imagemArquivo", "A imagem deve ter no máximo 5 MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(playlist);

            playlist.QuantidadeMusicas = 0;

            if (imagemArquivo != null && imagemArquivo.Length > 0)
            {
                playlist.CaminhoImagem = await SalvarImagem(imagemArquivo);

                if (playlist.CaminhoImagem == null)
                {
                    ModelState.AddModelError("imagemArquivo", "Não foi possível salvar a imagem.");
                    return View(playlist);
                }
            }

            _context.Playlist.Add(playlist);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var playlist = await _context.Playlist
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            return View(playlist);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, Playlist dados, IFormFile? imagemArquivo)
        {
            if (id != dados.IdPlaylist)
                return BadRequest();

            var playlist = await _context.Playlist
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            ModelState.Remove("IdUsuarioNavigation");
            ModelState.Remove("Playlist_Musica");

            if (imagemArquivo != null && imagemArquivo.Length > 0)
            {
                string extensao = Path.GetExtension(imagemArquivo.FileName).ToLowerInvariant();

                string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

                if (!extensoesPermitidas.Contains(extensao))
                {
                    ModelState.AddModelError("imagemArquivo", "Selecione uma imagem JPG, JPEG, PNG, GIF ou WEBP.");
                }
                else if (imagemArquivo.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("imagemArquivo", "A imagem deve ter no máximo 5 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                dados.CaminhoImagem = playlist.CaminhoImagem;
                return View(dados);
            }

            playlist.Nome = dados.Nome;

            if (imagemArquivo != null && imagemArquivo.Length > 0)
            {
                string? novaImagem = await SalvarImagem(imagemArquivo);

                if (novaImagem == null)
                {
                    ModelState.AddModelError("imagemArquivo", "Não foi possível salvar a imagem.");
                    dados.CaminhoImagem = playlist.CaminhoImagem;
                    return View(dados);
                }

                playlist.CaminhoImagem = novaImagem;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excluir(int id)
        {
            var playlist = await _context.Playlist
                .Include(p => p.Playlist_Musica)
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            _context.Playlist_Musica.RemoveRange(playlist.Playlist_Musica);
            _context.Playlist.Remove(playlist);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GerenciarMusicas(int id, string? pesquisa)
        {
            var playlist = await BuscarPlaylist(id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            var consulta = _context.Musica
                .Include(m => m.IdArtistaNavigation)
                .Include(m => m.IdAlbumNavigation)
                .Include(m => m.Musica_Genero)
                    .ThenInclude(mg => mg.IdGeneroNavigation)
                .Where(m => !_context.Playlist_Musica
                    .Any(pm => pm.IdPlaylist == id && pm.IdMusica == m.IdMusica));

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                string termo = pesquisa.Trim();
                consulta = consulta.Where(m => m.Nome.Contains(termo));
            }

            var musicasDisponiveis = await consulta
                .OrderBy(m => m.Nome)
                .ToListAsync();

            ViewBag.MusicasDisponiveis = musicasDisponiveis;
            ViewBag.Pesquisa = pesquisa;

            return View(playlist);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarMusica(int idPlaylist, int idMusica, string? pesquisa)
        {
            var playlist = await _context.Playlist
                .FirstOrDefaultAsync(p => p.IdPlaylist == idPlaylist);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            bool musicaExiste = await _context.Musica
                .AnyAsync(m => m.IdMusica == idMusica);

            if (!musicaExiste)
                return NotFound();

            bool jaExiste = await _context.Playlist_Musica
                .AnyAsync(pm => pm.IdPlaylist == idPlaylist && pm.IdMusica == idMusica);

            if (!jaExiste)
            {
                _context.Playlist_Musica.Add(new Playlist_Musica
                {
                    IdPlaylist = idPlaylist,
                    IdMusica = idMusica
                });

                playlist.QuantidadeMusicas = await _context.Playlist_Musica
                    .CountAsync(pm => pm.IdPlaylist == idPlaylist) + 1;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(GerenciarMusicas), new
            {
                id = idPlaylist,
                pesquisa = pesquisa
            });
        }

        
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> RemoverMusica(int idPlaylist, int idMusica, string? pesquisa)
{
    var playlist = await _context.Playlist
        .FirstOrDefaultAsync(p => p.IdPlaylist == idPlaylist);

    if (playlist == null)
        return NotFound();

    if (!PodeAcessarPlaylist(playlist))
        return Forbid();

    var relacao = await _context.Playlist_Musica
        .FirstOrDefaultAsync(pm =>
            pm.IdPlaylist == idPlaylist &&
            pm.IdMusica == idMusica);

    if (relacao != null)
    {
        _context.Playlist_Musica.Remove(relacao);
        await _context.SaveChangesAsync();

        playlist.QuantidadeMusicas = await _context.Playlist_Musica
            .CountAsync(pm => pm.IdPlaylist == idPlaylist);

        await _context.SaveChangesAsync();
    }

    return RedirectToAction(nameof(Detalhes), new { id = idPlaylist });
}

    }
}
