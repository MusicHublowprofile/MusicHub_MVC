using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels;

public record DetalheMusicaViewModel(Musica Musica, bool Curtida, string? Retorno);

public record DetalheAlbumViewModel(Album Album, IReadOnlySet<int> Curtidas, string? Retorno);

public static class DetalhesCatalogo
{
    public static string FormatarDuracao(int segundos) => $"{segundos / 60}:{segundos % 60:00}";
}
