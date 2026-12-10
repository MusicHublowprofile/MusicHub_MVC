
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;
using MusicHub_MVC.Models;

namespace MusicHub_MVC.Controllers
{
    [Authorize(Roles = "Cliente,Administrador")]
    public class PlaylisttController(AppDbContext context) : Controller
    {
        private readonly AppDbContext _context = context;

        private int ObterIdUsuario()
        {
            string? id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(id, out int resultado) ? resultado : 0;
        }

        private bool EhAdministrador()
        {
            return User.IsInRole("Administrador");
        }

        private IQueryable<Playlist> ConsultaPlaylists()
        {
            return _context.Playlist
                .Include(p => p.IdClienteNavigation)
                .Include(p => p.Playlist_Musica)
                    .ThenInclude(pm => pm.IdMusicaNavigation);
        }

        private async Task<Playlist?> BuscarPlaylist(int id)
        {
            return await ConsultaPlaylists()
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);
        }

        private bool PodeAcessarPlaylist(Playlist playlist)
        {
            return EhAdministrador() || playlist.IdCliente == ObterIdUsuario();
        }

        public async Task<IActionResult> Index()
        {
            IQueryable<Playlist> consulta = ConsultaPlaylists();

            if (!EhAdministrador())
            {
                int idCliente = ObterIdUsuario();
                consulta = consulta.Where(p => p.IdCliente == idCliente);
            }

            return View(await consulta.OrderBy(p => p.Nome).ToListAsync());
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
        public async Task<IActionResult> Criar(Playlist playlist)
        {
            if (!EhAdministrador())
            {
                playlist.IdCliente = ObterIdUsuario();
            }
            else if (playlist.IdCliente <= 0)
            {
                ModelState.AddModelError("IdCliente", "Informe o cliente da playlist.");
            }

            ModelState.Remove("IdClienteNavigation");
            ModelState.Remove("Playlist_Musica");

            if (!ModelState.IsValid)
                return View(playlist);

            playlist.QuantidadeMusicas = 0;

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
        public async Task<IActionResult> Editar(int id, Playlist dados)
        {
            if (id != dados.IdPlaylist)
                return BadRequest();

            var playlist = await _context.Playlist
                .FirstOrDefaultAsync(p => p.IdPlaylist == id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            ModelState.Remove("IdClienteNavigation");
            ModelState.Remove("Playlist_Musica");

            if (!ModelState.IsValid)
                return View(dados);

            playlist.Nome = dados.Nome;
            playlist.CaminhoImagem = dados.CaminhoImagem;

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
        public async Task<IActionResult> GerenciarMusicas(int id)
        {
            var playlist = await BuscarPlaylist(id);

            if (playlist == null)
                return NotFound();

            if (!PodeAcessarPlaylist(playlist))
                return Forbid();

            var musicasDisponiveis = await _context.Musica
                .Where(m => !_context.Playlist_Musica
                    .Any(pm => pm.IdPlaylist == id && pm.IdMusica == m.IdMusica))
                .OrderBy(m => m.Nome)
                .ToListAsync();

            ViewBag.Playlist = playlist;
            ViewBag.MusicasDisponiveis = musicasDisponiveis;

            return View(playlist);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarMusica(int idPlaylist, int idMusica)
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

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(GerenciarMusicas), new { id = idPlaylist });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoverMusica(int idPlaylist, int idMusica)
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
            }

            return RedirectToAction(nameof(GerenciarMusicas), new { id = idPlaylist });
        }
    }
}
