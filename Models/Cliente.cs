using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Cliente
{
    public int IdCliente { get; set; }

    public string? Celular { get; set; }

    public DateOnly? DataNascimento { get; set; }

    public virtual ICollection<Favorito> Favorito { get; set; } = new List<Favorito>();

    public virtual Usuario IdClienteNavigation { get; set; } = null!;

    public virtual ICollection<Playlist> Playlist { get; set; } = new List<Playlist>();
}
