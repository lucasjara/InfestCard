using System.Net;
using InfestCard.Models;
using InfestCard.Services.Interfaces;

namespace InfestCard.Services.Implementations;

public sealed class CardImageService(HttpClient httpClient) : ICardImageService
{
    private const string PlaceholderResource = "card_placeholder.svg";
    private const long MaxImageSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".svg"
    };
    private static readonly HashSet<string> BlockedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "localhost", "127.0.0.1", "::1", "0.0.0.0",
        "169.254.169.254",
        "metadata.google.internal",
        "metadata.azure.com",
        "metadata.packet.net"
    };
    private static readonly (IPAddress Address, int PrefixLength)[] PrivateRanges =
    [
        (IPAddress.Parse("10.0.0.0"), 8),
        (IPAddress.Parse("172.16.0.0"), 12),
        (IPAddress.Parse("192.168.0.0"), 16),
        (IPAddress.Parse("169.254.0.0"), 16),
        (IPAddress.Parse("127.0.0.0"), 8),
        (IPAddress.Parse("fc00::"), 7),
        (IPAddress.Parse("fe80::"), 10)
    ];

    public async Task<Card> PrepareImageAsync(
        Card card,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);
        cancellationToken.ThrowIfCancellationRequested();

        if (IsUsableLocalImage(card.LocalImagePath))
        {
            return card;
        }

        if (Uri.TryCreate(card.ImageUrl, UriKind.Absolute, out var imageUri) &&
            (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps))
        {
            if (IsBlockedUri(imageUri))
            {
#if DEBUG
                System.Diagnostics.Debug.WriteLine($"[INFESTCard][Image] Bloqueada URI no permitida: {imageUri.Host}");
#endif
                return CopyWithLocalImagePath(card, GetPlaceholderResource());
            }

            var localImagePath = await DownloadIfNeededAsync(card.Id, imageUri, cancellationToken);
            if (localImagePath is not null)
            {
                return CopyWithLocalImagePath(card, localImagePath);
            }
        }

        return CopyWithLocalImagePath(card, GetPlaceholderResource());
    }

    public async Task<string?> GetOrDownloadImageAsync(
        string key,
        string imageUrl,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var imageUri) ||
            (imageUri.Scheme != Uri.UriSchemeHttp && imageUri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        if (IsBlockedUri(imageUri))
        {
            return null;
        }

        return await DownloadIfNeededAsync(key, imageUri, cancellationToken);
    }

    private static bool IsBlockedUri(Uri uri)
    {
        if (BlockedHosts.Contains(uri.Host))
        {
            return true;
        }

        if (IPAddress.TryParse(uri.Host, out var ip))
        {
            foreach (var (rangeStart, prefixLength) in PrivateRanges)
            {
                if (IsInCidrRange(ip, rangeStart, prefixLength))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsInCidrRange(IPAddress ip, IPAddress rangeStart, int prefixLength)
    {
        var ipBytes = ip.GetAddressBytes();
        var rangeBytes = rangeStart.GetAddressBytes();

        if (ipBytes.Length != rangeBytes.Length)
        {
            return false;
        }

        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var i = 0; i < fullBytes; i++)
        {
            if (ipBytes[i] != rangeBytes[i])
            {
                return false;
            }
        }

        if (remainingBits > 0 && fullBytes < ipBytes.Length)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((ipBytes[fullBytes] & mask) != (rangeBytes[fullBytes] & mask))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<string?> DownloadIfNeededAsync(
        string cardId,
        Uri imageUri,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(imageUri.AbsolutePath);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            extension = ".img";
        }

        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(cardId + imageUri.AbsoluteUri)))[..16];
        var fileName = $"card_{hash}{extension}";
        var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);

        if (File.Exists(filePath) && new FileInfo(filePath).Length > 0)
        {
            return filePath;
        }

        try
        {
            using var response = await httpClient.GetAsync(imageUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var contentLength = response.Content.Headers.ContentLength;
            if (contentLength.HasValue && contentLength.Value > MaxImageSize)
            {
#if DEBUG
                System.Diagnostics.Debug.WriteLine($"[INFESTCard][Image] Imagen demasiado grande: {contentLength.Value} bytes");
#endif
                return null;
            }

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var destination = File.Create(filePath);
            await CopyWithLimitAsync(source, destination, MaxImageSize, cancellationToken);

            return new FileInfo(filePath).Length > 0 ? filePath : null;
        }
        catch (HttpRequestException exception)
        {
#if DEBUG
            System.Diagnostics.Debug.WriteLine($"[INFESTCard][Image] Descarga fallida: {exception.Message}");
#endif
            TryDelete(filePath);
            return null;
        }
        catch (IOException exception)
        {
#if DEBUG
            System.Diagnostics.Debug.WriteLine($"[INFESTCard][Image] Guardado fallido: {exception.Message}");
#endif
            TryDelete(filePath);
            return null;
        }
    }

    private static async Task CopyWithLimitAsync(Stream source, Stream destination, long maxBytes, CancellationToken ct)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new IOException("Image exceeds maximum allowed size");
            }
            await destination.WriteAsync(buffer.AsMemory(0, read), ct);
        }
    }

    private static string GetPlaceholderResource() => PlaceholderResource;

    private static bool IsUsableLocalImage(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path) && new FileInfo(path).Length > 0;

    private static Card CopyWithLocalImagePath(Card card, string localImagePath) => new()
    {
        Id = card.Id,
        Type = card.Type,
        Name = card.Name,
        Description = card.Description,
        Category = card.Category,
        Level = card.Level,
        Image = card.Image,
        ImageUrl = card.ImageUrl,
        CreatedAt = card.CreatedAt,
        LocalImagePath = localImagePath,
        Quantity = card.Quantity
    };

    private static void TryDelete(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (IOException)
        {
        }
    }
}
