using System;
using System.Collections.Generic;

namespace MusicHub_MVC.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public const string PrefixoNomeUsuario = "usuario-";

    public string NomeLegado { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Senha { get; set; } = null!;

    public string? NomeUsuarioCadastrado { get; set; }

    public string NomeUsuario => ObterNomeUsuario(IdUsuario, NomeUsuarioCadastrado);

    public static string ObterNomeUsuario(int id, string? nomeUsuario) =>
        string.IsNullOrWhiteSpace(nomeUsuario) ? PrefixoNomeUsuario + id : nomeUsuario.Trim();

    public DateTime DataCadastro { get; set; }

    public string? CaminhoFoto { get; set; }

    public bool Excluido { get; set; }

    public virtual Administrador? Administrador { get; set; }

    public virtual Cliente? Cliente { get; set; }

    public virtual ICollection<Playlist> Playlist { get; set; } = new List<Playlist>();
    public virtual ICollection<Favorito> Favorito { get; set; } = new List<Favorito>();
}
