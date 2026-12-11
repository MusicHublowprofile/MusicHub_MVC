using System.ComponentModel.DataAnnotations;

namespace MusicHub_MVC.ViewModels;

public class RegistroViewModel
{
    [Required(ErrorMessage = "Informe o nome de usuário.")]
    [StringLength(100)]
    [Display(Name = "Nome de usuário")]
    public string NomeUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(150)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter de 8 a 100 caracteres.")]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme sua senha.")]
    [Compare(nameof(Senha), ErrorMessage = "As senhas não coincidem.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirme sua senha")]
    public string ConfirmarSenha { get; set; } = string.Empty;

    [Display(Name = "Sou administrador")]
    public bool SouAdministrador { get; set; }

    [DataType(DataType.Password)]
    [StringLength(200)]
    [Display(Name = "Código de administrador")]
    public string? CodigoAdministrador { get; set; }
}
