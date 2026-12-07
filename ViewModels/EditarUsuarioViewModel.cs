using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MusicHub_MVC.ViewModels;

public class EditarUsuarioViewModel
{
    public int IdUsuario { get; set; }

    [Required(ErrorMessage = "Informe o nome completo.")]
    [StringLength(100)]
    public string Nome { get; set; } = string.Empty;

    [StringLength(100)]
    public string? NomeExibicao { get; set; }

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter de 6 a 100 caracteres.")]
    [DataType(DataType.Password)]
    public string? Senha { get; set; }

    // O perfil e a foto atual são definidos pelo servidor, não pelo formulário.
    [BindNever]
    public string TipoUsuario { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Celular { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? DataNascimento { get; set; }

    [BindNever]
    public string? CaminhoFoto { get; set; }

    public IFormFile? Foto { get; set; }
}
