
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels
{
    public class CadastrarMusicaViewModel
    {
        [Required(ErrorMessage = "Informe o nome da música.")]
        [StringLength(200)]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecione um artista.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecione um artista válido.")]
        public int? IdArtista { get; set; }

        public int IdMusica { get; set; }

        public string? CaminhoImagemAtual { get; set; }
        
        public int? IdAlbum { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "O número da faixa deve ser maior que zero.")]
        public int? Numero_faixa { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "A duração deve ser maior que zero.")]
        public int? Duracao_msc { get; set; }

        [StringLength(100)]
        public string? Producao { get; set; }

        [StringLength(50)]
        public string? Idioma { get; set; }

        public IFormFile? ArquivoImagem { get; set; }

        public int[] GenerosSelecionados { get; set; } = Array.Empty<int>();

        public List<Artista> Artistas { get; set; } = new List<Artista>();

        public List<Album> Albuns { get; set; } = new List<Album>();

        public List<Genero> Generos { get; set; } = new List<Genero>();

    }
}
