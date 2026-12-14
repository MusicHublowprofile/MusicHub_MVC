using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class EditarPlaylistViewModel : CadastrarPlaylistViewModel
{
    [BindNever]
    public int IdPlaylist { get; set; }
}
