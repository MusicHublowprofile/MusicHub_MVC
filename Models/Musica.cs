using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Musica
{
    public int IdMusica { get; set; }

    public int IdArtista { get; set; }

    public int? IdAlbum { get; set; }

    public string Nome { get; set; } = null!;

    public int? Duracao_msc { get; set; }

    public string? Producao { get; set; }

    public string? Idioma { get; set; }

    public string? CaminhoImagem { get; set; }

    public int? Numero_faixa { get; set; }

    public virtual ICollection<Favorito> Favorito { get; set; } = new List<Favorito>();

    public virtual Album? IdAlbumNavigation { get; set; }

    public virtual Artista IdArtistaNavigation { get; set; } = null!;

    public virtual ICollection<Musica_Genero> Musica_Genero { get; set; } = new List<Musica_Genero>();

    public virtual ICollection<Playlist_Musica> Playlist_Musica { get; set; } = new List<Playlist_Musica>();
}
