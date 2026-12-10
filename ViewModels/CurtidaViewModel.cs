namespace MusicHub_MVC.ViewModels;

public record CurtidaViewModel(
    int IdMusica,
    string Nome,
    string Artista,
    string? Album,
    string? CaminhoImagem,
    string? CaminhoImagemAlbum,
    int? DuracaoEmSegundos);

public record BotaoCurtidaViewModel(int IdMusica, string Nome, bool Curtida);
