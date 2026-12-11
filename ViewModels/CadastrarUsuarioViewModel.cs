using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MusicHub_MVC.ViewModels;

public class CadastrarUsuarioViewModel
{
    [Required(ErrorMessage = "Informe o nome de usuário.")]
    [StringLength(100)]
    [Display(Name = "Nome de usuário")]
    public string NomeUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter de 6 a 100 caracteres.")]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a senha.")]
    [Compare(nameof(Senha), ErrorMessage = "As senhas não coincidem.")]
    [DataType(DataType.Password)]
    public string ConfirmarSenha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecione o perfil.")]
    public string TipoUsuario { get; set; } = string.Empty;

    public IFormFile? Foto { get; set; }
}
