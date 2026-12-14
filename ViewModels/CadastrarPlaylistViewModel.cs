using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class CadastrarPlaylistViewModel
{
    [Required(ErrorMessage = "Informe o nome da playlist.")]
    [StringLength(50, ErrorMessage = "Use até 50 caracteres no nome.")]
    public string Nome { get; set; } = string.Empty;

    [Display(Name = "Capa da playlist")]
    public IFormFile? Foto { get; set; }

    [BindNever]
    public string? CapaAtual { get; set; }
}
