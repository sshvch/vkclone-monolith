using Microsoft.AspNetCore.Http;
using Shared.Errors;
using System.Text.Json.Serialization;

namespace Shared;

public class Attachment
{
    public const int MiB = 1024 * 1024;
    public const int AvatarLimit = 5 * MiB;
    public const int PhotoLimit = 25 * MiB;
    public const int FileLimit = 100 * MiB;

    public string Name { get; set; } = "";
    public long Size { get; set; }
    public string? ImageType { get; set; }
    [JsonIgnore]
    public byte[] Data { get; set; } = [];

    public static async Task<Attachment> ReadAsync(IFormFile file, CancellationToken token, int limit = FileLimit)
    {
        if (file.Length <= 0 || file.Length > limit)
            throw new ValidationException($"Выберите непустой файл до {limit / MiB} МБ");

        var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name.Any(char.IsControl))
            throw new ValidationException("Недопустимое имя файла");

        await using var stream = file.OpenReadStream();
        var header = new byte[Math.Min(file.Length, 12)];
        await stream.ReadExactlyAsync(header, token);
        var imageType = Detect(header);
        if (file.Length > PhotoLimit && (imageType != null ||
            file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)))
            throw new ValidationException($"Фото должно быть до {PhotoLimit / MiB} МБ");

        var bytes = new byte[file.Length];
        header.CopyTo(bytes, 0);
        await stream.ReadExactlyAsync(bytes.AsMemory(header.Length), token);
        return new Attachment { Name = name, Size = bytes.Length, Data = bytes, ImageType = imageType };
    }

    private static string? Detect(ReadOnlySpan<byte> data) => data switch
    {
        [0xff, 0xd8, 0xff, ..] => "image/jpeg",
        [137, 80, 78, 71, 13, 10, 26, 10, ..] => "image/png",
        _ when data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8) => "image/gif",
        _ when data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8) => "image/webp",
        _ => null
    };
}
