using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Favorito
{
    public int IdFavorito { get; set; }

    public int IdCliente { get; set; }

    public int IdMusica { get; set; }

    public DateTime DataFavorito { get; set; }

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual Musica IdMusicaNavigation { get; set; } = null!;
}
