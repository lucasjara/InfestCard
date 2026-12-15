using System.Text.Json;
using InfestCard.Models;
using InfestCard.Services.Interfaces.Minecraft;
using Microsoft.Maui.Storage;

namespace InfestCard.Services.Implementations.Minecraft;

public sealed class MinecraftCatalogService(HttpClient httpClient) : IMinecraftCatalogService
{
    private const string MobsEndpoint =
        "https://api.mc-craft.com/mobs/en";

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly string cacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "minecraft-catalog.json");
    private readonly string cacheExpiryFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "minecraft-catalog.expires");
    private IReadOnlyList<MinecraftCatalogEntry>? catalog;

    public async Task<IReadOnlyList<MinecraftCatalogEntry>> GetCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        if (catalog is not null)
            return catalog;

        await loadLock.WaitAsync(cancellationToken);
        try
        {
            if (catalog is not null)
                return catalog;

            var cachedCatalog = await TryReadCacheAsync(cancellationToken);
            if (cachedCatalog is not null)
            {
                catalog = cachedCatalog;
                return catalog;
            }

            using var response = await httpClient.GetAsync(
                MobsEndpoint,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(
                cancellationToken);
            var catalogResponse = await JsonSerializer.DeserializeAsync<MinecraftCatalogResponse>(
                stream,
                SerializerOptions,
                cancellationToken);

            var mobs = catalogResponse?.Categories?.Values
                .SelectMany(categoryMobs => categoryMobs)
                .ToArray();

            if (mobs is null || mobs.Length == 0)
            {
                throw new InvalidDataException(
                    "MC-Craft API no devolvió mobs en sus categorías.");
            }

            var downloadedCatalog = mobs
                .Select(mob => new MinecraftCatalogEntry
                {
                    Id = mob.Id,
                    Name = mob.Name,
                    Type = mob.Type,
                    Category = mob.Category,
                    ImageUrl = mob.Icon
                })
                .Where(entry => !string.IsNullOrWhiteSpace(entry.ImageUrl))
                .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (!IsValidCatalog(downloadedCatalog))
            {
                throw new InvalidDataException(
                    "MC-Craft API devolvió mobs sin identificadores, nombres o imágenes válidas.");
            }

            var serializedCatalog = JsonSerializer.Serialize(
                downloadedCatalog,
                SerializerOptions);
            await File.WriteAllTextAsync(
                cacheFilePath,
                serializedCatalog,
                cancellationToken);
            await File.WriteAllTextAsync(
                cacheExpiryFilePath,
                (DateTimeOffset.UtcNow + CacheTtl).ToString("O"),
                cancellationToken);

            catalog = downloadedCatalog;
            return catalog;
        }
        finally
        {
            loadLock.Release();
        }
    }

    private async Task<MinecraftCatalogEntry[]?> TryReadCacheAsync(
        CancellationToken cancellationToken)
    {
        if (!File.Exists(cacheFilePath) || !File.Exists(cacheExpiryFilePath))
            return null;

        string expiryText;
        try
        {
            expiryText = await File.ReadAllTextAsync(cacheExpiryFilePath, cancellationToken);
        }
        catch (IOException)
        {
            DeleteCacheFiles();
            return null;
        }

        if (!DateTimeOffset.TryParse(expiryText, out var expiresAt) ||
            expiresAt <= DateTimeOffset.UtcNow)
        {
            DeleteCacheFiles();
            return null;
        }

        await using var stream = File.OpenRead(cacheFilePath);
        MinecraftCatalogEntry[]? cachedCatalog;
        try
        {
            cachedCatalog = await JsonSerializer.DeserializeAsync<MinecraftCatalogEntry[]>(
                stream,
                SerializerOptions,
                cancellationToken);
        }
        catch (JsonException)
        {
            DeleteCacheFiles();
            return null;
        }

        if (!IsValidCatalog(cachedCatalog))
        {
            DeleteCacheFiles();
            return null;
        }

        return cachedCatalog;
    }

    private static bool IsValidCatalog(
        IReadOnlyCollection<MinecraftCatalogEntry>? entries)
    {
        return entries is { Count: > 0 } && entries.All(entry =>
            !string.IsNullOrWhiteSpace(entry.Id) &&
            !string.IsNullOrWhiteSpace(entry.Name) &&
            Uri.TryCreate(entry.ImageUrl, UriKind.Absolute, out var imageUri) &&
            (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps));
    }

    private void DeleteCacheFiles()
    {
        try { File.Delete(cacheFilePath); } catch (IOException) { }
        try { File.Delete(cacheExpiryFilePath); } catch (IOException) { }
    }

    private sealed class MinecraftCatalogResponse
    {
        public Dictionary<string, List<MinecraftMobItem>>? Categories { get; init; }
    }

    private sealed class MinecraftMobItem
    {
        public string Id { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string Type { get; init; } = string.Empty;

        public string Category { get; init; } = string.Empty;

        public string Icon { get; init; } = string.Empty;
    }
}
