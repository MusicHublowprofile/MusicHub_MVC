using Microsoft.AspNetCore.Mvc.ModelBinding;
using SkiaSharp;

namespace MusicHub_MVC.Infraestrutura;

internal sealed class FotosCatalogo
{
    private const int TamanhoMaximoFoto = 5 * 1024 * 1024;
    private const int MaximoPixelsFoto = 16_000_000;
    private readonly IWebHostEnvironment _environment;
    private readonly string _pasta;

    public FotosCatalogo(IWebHostEnvironment environment, string pasta)
    {
        _environment = environment;
        _pasta = pasta;
    }

    public string? Disponivel(string? caminho) => Disponivel(_environment, caminho);

    public static string? CapaMusica(IWebHostEnvironment ambiente, string? caminho, string? capaAlbum)
    {
        caminho = caminho?.Trim();
        if (!string.IsNullOrEmpty(caminho) && !caminho.Contains('/') && !caminho.Contains('\\') && !caminho.Contains(':'))
            caminho = "imgs/musicas/" + caminho;

        return Disponivel(ambiente, caminho) ?? Disponivel(ambiente, capaAlbum);
    }

    public static string? Disponivel(IWebHostEnvironment ambiente, string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return null;
        var relativo = Uri.UnescapeDataString(caminho.Trim().TrimStart('~', '/'));
        if (relativo.Contains(':') || relativo.Contains('\\')) return null;

        var arquivo = ambiente.WebRootFileProvider.GetFileInfo(relativo);
        if (!arquivo.Exists || arquivo.IsDirectory) return null;

        return "~/" + string.Join('/', relativo.Split('/').Select(Uri.EscapeDataString));
    }

    public async Task<string?> Receber(IFormFile? foto, ModelStateDictionary modelState)
    {
        if (foto == null) return null;
        if (foto.Length == 0 || foto.Length > TamanhoMaximoFoto)
        {
            modelState.AddModelError("Foto", "Envie uma imagem válida de até 5 MB.");
            return null;
        }

        string? caminho = null;
        try
        {
            var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
            SKEncodedImageFormat? formato = extensao switch
            {
                ".jpg" or ".jpeg" => SKEncodedImageFormat.Jpeg,
                ".png" => SKEncodedImageFormat.Png,
                ".webp" => SKEncodedImageFormat.Webp,
                _ => null
            };
            if (formato is null || !ImagemValida(foto, formato.Value))
            {
                modelState.AddModelError("Foto", "Selecione uma imagem JPG, PNG ou WebP válida, de até 16 megapixels.");
                return null;
            }

            Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, _pasta));
            caminho = _pasta + Guid.NewGuid().ToString("N") + extensao;
            using var destino = new FileStream(Path.Combine(_environment.WebRootPath, caminho), FileMode.CreateNew);
            using var origem = foto.OpenReadStream();
            await origem.CopyToAsync(destino);
            return caminho;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Remover(caminho);
            modelState.AddModelError("Foto", "Não foi possível salvar a imagem.");
            return null;
        }
    }

    private static bool ImagemValida(IFormFile foto, SKEncodedImageFormat formato)
    {
        using var origem = foto.OpenReadStream();
        using var codec = SKCodec.Create(origem);
        if (codec == null || codec.EncodedFormat != formato) return false;

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > MaximoPixelsFoto)
            return false;

        using var bitmap = new SKBitmap(info);
        return codec.GetPixels(info, bitmap.GetPixels()) == SKCodecResult.Success;
    }

    public void Remover(string? caminho)
    {
        if (caminho == null || !caminho.StartsWith(_pasta, StringComparison.Ordinal)) return;
        var nome = caminho[_pasta.Length..];
        if (nome != Path.GetFileName(nome) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(nome), "N", out _))
            return;

        try { System.IO.File.Delete(Path.Combine(_environment.WebRootPath, caminho)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
