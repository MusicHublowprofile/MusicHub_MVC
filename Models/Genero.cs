using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Genero
{
    public int IdGenero { get; set; }

    public string Nome { get; set; } = null!;

    public virtual ICollection<Musica_Genero> Musica_Genero { get; set; } = new List<Musica_Genero>();
}
