using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels;

public record ResumoPlaylist(int IdPlaylist, string Nome, string? Capa, int Quantidade);

public record DetalhesPlaylistViewModel(int IdPlaylist, string Nome, string? Capa, string Proprietario,
    IReadOnlyList<Musica> Musicas, IReadOnlySet<int> Curtidas)
{
    public ResumoMusicas Resumo => ResumoMusicas.Criar(Musicas.Select(m => m.Duracao_msc));
}

public record CatalogoPlaylistViewModel(int IdPlaylist, string Nome, IReadOnlyList<Musica> Musicas,
    IReadOnlySet<int> Adicionadas, IReadOnlySet<int> Curtidas, string? Busca, int Pagina, bool TemProxima);

public record EscolherPlaylistViewModel(Musica Musica, IReadOnlyList<ResumoPlaylist> Playlists,
    IReadOnlySet<int> JaAdicionada);
