using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Favorito
{
    public int IdFavorito { get; set; }

    public int IdUsuario { get; set; }

    public int IdMusica { get; set; }

    public DateTime DataFavorito { get; set; }

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    public virtual Musica IdMusicaNavigation { get; set; } = null!;
}
