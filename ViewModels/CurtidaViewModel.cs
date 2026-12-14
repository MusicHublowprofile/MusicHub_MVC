namespace MusicHub_MVC.ViewModels;

public record CurtidaViewModel(
    int IdMusica,
    int? IdAlbum,
    string Nome,
    string Artista,
    string? Album,
    string? CaminhoImagem,
    string? CaminhoImagemAlbum,
    int? DuracaoEmSegundos);

public record BotaoCurtidaViewModel(int IdMusica, string Nome, bool Curtida);

public record MenuAcoesMusicaViewModel(int IdMusica, string Nome, int? IdAlbum,
    bool Curtida = false, int? IdPlaylist = null);

public record ResumoMusicas(int Quantidade, string Duracao)
{
    public static ResumoMusicas Criar(IEnumerable<int?> duracoes)
    {
        int quantidade = 0;
        int conhecidas = 0;
        long segundos = 0;
        foreach (int? duracao in duracoes)
        {
            quantidade++;
            if (duracao is not >= 0) continue;
            conhecidas++;
            segundos += duracao.Value;
        }
        string tempo = $"{segundos / 60}:{segundos % 60:00}";
        if (conhecidas == quantidade) return new(quantidade, tempo);
        return new(quantidade, conhecidas == 0 ? "Duração não informada" : $"Duração conhecida {tempo}");
    }
}

public record PlaylistCurtidasViewModel(IReadOnlyList<CurtidaViewModel> Musicas, ResumoMusicas Resumo);
