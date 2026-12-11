
using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Playlist
{
    public int IdPlaylist { get; set; }

    public int IdUsuario { get; set; }

    public string Nome { get; set; } = null!;

    public int QuantidadeMusicas { get; set; }

    public string? CaminhoImagem { get; set; }

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    public virtual ICollection<Playlist_Musica> Playlist_Musica { get; set; } = new List<Playlist_Musica>();
}
