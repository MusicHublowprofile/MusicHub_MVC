using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class EditarAlbumViewModel : CadastrarAlbumViewModel
{
    [BindNever]
    public int IdAlbum { get; set; }

    [BindNever]
    public string? ArtistaVinculado { get; set; }
}
