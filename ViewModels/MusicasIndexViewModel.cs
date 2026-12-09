using MusicHub_MVC.Models;

namespace MusicHub_MVC.ViewModels
{
    public class MusicasIndexViewModel
    {
        public List<Musica> Musicas { get; set; } = new List<Musica>();

        public List<Genero> Generos { get; set; } = new List<Genero>();
    }
}