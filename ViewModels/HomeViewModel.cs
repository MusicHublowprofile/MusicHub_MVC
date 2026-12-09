using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels;

public class HomeViewModel
{
    public string? Busca { get; set; }
    public int TotalUsuarios { get; set; }
    public int TotalArtistas { get; set; }
    public int TotalAlbuns { get; set; }
    public int TotalMusicas { get; set; }
    public List<Artista> Artistas { get; set; } = new();
    public List<Album> Albuns { get; set; } = new();
    public List<Musica> Musicas { get; set; } = new();
}
