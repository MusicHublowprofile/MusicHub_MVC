using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public string Nome { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Senha { get; set; } = null!;

    public string? NomeExibicao { get; set; }

    public DateTime DataCadastro { get; set; }

    public string? CaminhoFoto { get; set; }

    public bool Excluido { get; set; }

    public virtual Administrador? Administrador { get; set; }

    public virtual Cliente? Cliente { get; set; }
}
