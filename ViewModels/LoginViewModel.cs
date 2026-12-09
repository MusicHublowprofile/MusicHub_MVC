using System.ComponentModel.DataAnnotations;

namespace MusicHub_MVC.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(150)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    [StringLength(100)]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;
}
