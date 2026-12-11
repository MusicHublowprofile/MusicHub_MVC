using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels;

public record CatalogoArtistasViewModel(
    IReadOnlyList<Artista> Artistas,
    Artista? ArtistaSelecionado,
    IReadOnlyList<Musica> Musicas,
    HashSet<int> Curtidas, string? Busca = null);

public record CatalogoMusicasViewModel(IReadOnlyList<Musica> Musicas, IReadOnlySet<int> Curtidas);
