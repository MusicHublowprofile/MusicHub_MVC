using System.ComponentModel.DataAnnotations;

namespace MusicHub_MVC.ViewModels;

public class RegistroViewModel
{
    [Required(ErrorMessage = "Informe seu nome.")]
    [StringLength(100)]
    public string Nome { get; set; } = string.Empty;

    [Display(Name = "Nome de exibição")]
    [StringLength(100)]
    public string? NomeExibicao { get; set; }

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

    [StringLength(20)]
    [DataType(DataType.PhoneNumber)]
    public string? Celular { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Data de nascimento")]
    public DateOnly? DataNascimento { get; set; }

    [Display(Name = "Sou administrador")]
    public bool SouAdministrador { get; set; }

    [DataType(DataType.Password)]
    [StringLength(200)]
    [Display(Name = "Código de administrador")]
    public string? CodigoAdministrador { get; set; }
}
