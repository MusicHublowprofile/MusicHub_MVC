using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class EditarArtistaViewModel : CadastrarArtistaViewModel
{
    [BindNever]
    public int IdArtista { get; set; }
}
