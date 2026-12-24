namespace ArkaPro.Business.Application.Services;

/// <summary>
/// Identifica PNG, JPEG e WebP pelos bytes iniciais do arquivo. Não confia no
/// Content-Type enviado pelo cliente, que pode vir errado ou ser forjado.
/// </summary>
public static class ImageFormatDetector
{
    public sealed record ImageFormat(string ContentType, string Extension);

    public static ImageFormat? Detect(ReadOnlySpan<byte> bytes)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return new ImageFormat("image/png", ".png");

        // JPEG: FF D8 FF
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return new ImageFormat("image/jpeg", ".jpg");

        // WebP: "RIFF" .... "WEBP"
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
            return new ImageFormat("image/webp", ".webp");

        return null;
    }
}
