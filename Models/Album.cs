using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Album
{
    public int IdAlbum { get; set; }

    public int IdArtista { get; set; }

    public string Titulo { get; set; } = null!;

    public int Duracao_album { get; set; }

    public int QuantidadeMusicas { get; set; }

    public string? CaminhoImagem { get; set; }

    public virtual Artista IdArtistaNavigation { get; set; } = null!;

    public virtual ICollection<Musica> Musica { get; set; } = new List<Musica>();
}
