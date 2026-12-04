using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Musica_Genero
{
    public int IdMusica_Genero { get; set; }

    public int IdMusica { get; set; }

    public int IdGenero { get; set; }

    public virtual Genero IdGeneroNavigation { get; set; } = null!;

    public virtual Musica IdMusicaNavigation { get; set; } = null!;
}
