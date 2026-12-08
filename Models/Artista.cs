using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Artista
{
    public int IdArtista { get; set; }

    public string? CaminhoImagem { get; set; }

    public string Nome { get; set; } = null!;

    public int OuvindoAgora { get; set; }

    public string? Populares { get; set; }

    public string? Discografia { get; set; }

    public virtual ICollection<Album> Album { get; set; } = new List<Album>();

    public virtual ICollection<Musica> Musica { get; set; } = new List<Musica>();
}
