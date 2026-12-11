using System.Data;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;

namespace MusicHub_MVC.Infraestrutura;

internal static class TotaisCatalogo
{
    public static async Task RecalcularAlbunsAsync(AppDbContext banco, IEnumerable<int> albuns)
    {
        foreach (int id in albuns)
        {
            var duracoes = await banco.Musica.Where(m => m.IdAlbum == id)
                .Select(m => m.Duracao_msc ?? 0)
                .ToListAsync();

            int quantidade = duracoes.Count;
            int duracao = duracoes.Sum();
            await banco.Album.Where(a => a.IdAlbum == id)
                .ExecuteUpdateAsync(c => c.SetProperty(a => a.QuantidadeMusicas, quantidade)
                    .SetProperty(a => a.Duracao_album, duracao));
        }
    }

    public static async Task RecalcularTudoAsync(AppDbContext banco)
    {
        await using var transacao = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var albuns = await banco.Album.OrderBy(a => a.IdAlbum).Select(a => a.IdAlbum).ToListAsync();
        await RecalcularAlbunsAsync(banco, albuns);

        var playlists = await banco.Playlist.OrderBy(p => p.IdPlaylist).Select(p => p.IdPlaylist).ToListAsync();
        foreach (int id in playlists)
        {
            var musicas = await banco.Playlist_Musica.Where(v => v.IdPlaylist == id)
                .Select(v => v.IdMusica)
                .ToListAsync();

            int quantidade = musicas.Count;
            await banco.Playlist.Where(p => p.IdPlaylist == id)
                .ExecuteUpdateAsync(c => c.SetProperty(p => p.QuantidadeMusicas, quantidade));
        }

        await transacao.CommitAsync();
    }
}
