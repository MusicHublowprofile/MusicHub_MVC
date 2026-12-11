
using System.ComponentModel.DataAnnotations;
using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels
{
    public class PlaylistViewModel
    {
        public int IdPlaylist { get; set; }

        public int IdCliente { get; set; }

        [Required(ErrorMessage = "O nome da playlist é obrigatório.")]
        [StringLength(50, ErrorMessage = "O nome deve ter no máximo 50 caracteres.")]
        public string Nome { get; set; } = "";

        public string? CaminhoImagem { get; set; }

        public List<Musica> Musicas { get; set; } = new();

        public int QuantidadeMusicas { get; set; }
    }

    public class AdicionarMusicaViewModel
    {
        public int IdPlaylist { get; set; }

        [Required(ErrorMessage = "Selecione uma música.")]
        public int IdMusica { get; set; }
    }
}
