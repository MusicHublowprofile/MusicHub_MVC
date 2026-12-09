using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class CadastrarArtistaViewModel
{
    [Required(ErrorMessage = "Informe o nome do artista.")]
    [StringLength(100, ErrorMessage = "Use até 100 caracteres no nome.")]
    public string Nome { get; set; } = string.Empty;

    [Display(Name = "Ouvintes registrados")]
    [Range(0, int.MaxValue, ErrorMessage = "Informe um número inteiro de ouvintes maior ou igual a zero.")]
    public int? OuvindoAgora { get; set; }

    [Display(Name = "Músicas populares")]
    [StringLength(1000, ErrorMessage = "Use até 1.000 caracteres em músicas populares.")]
    public string? Populares { get; set; }

    [StringLength(1000, ErrorMessage = "Use até 1.000 caracteres na discografia.")]
    public string? Discografia { get; set; }

    [Display(Name = "Foto do artista")]
    public IFormFile? Foto { get; set; }

    [BindNever]
    public string? CaminhoImagem { get; set; }
}
