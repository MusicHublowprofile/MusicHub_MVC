using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MusicHub_MVC.ViewModels;

public class CadastrarAlbumViewModel
{
    [Display(Name = "Título")]
    [Required(ErrorMessage = "Informe o título do álbum.")]
    [StringLength(200, ErrorMessage = "Use até 200 caracteres no título.")]
    public string Titulo { get; set; } = string.Empty;

    [Display(Name = "Artista")]
    [Required(ErrorMessage = "Selecione um artista.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um artista válido.")]
    public int? IdArtista { get; set; }

    [Display(Name = "Capa do álbum")]
    public IFormFile? Foto { get; set; }

    [BindNever]
    public string? CaminhoImagem { get; set; }

    [BindNever]
    public List<SelectListItem> Artistas { get; set; } = new();
}
