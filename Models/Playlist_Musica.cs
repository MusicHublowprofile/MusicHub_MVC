using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Playlist_Musica
{
    public int IdPlaylist_Musica { get; set; }

    public int IdPlaylist { get; set; }

    public int IdMusica { get; set; }

    public virtual Musica IdMusicaNavigation { get; set; } = null!;

    public virtual Playlist IdPlaylistNavigation { get; set; } = null!;
}
