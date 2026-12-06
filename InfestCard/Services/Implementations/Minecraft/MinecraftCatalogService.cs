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

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly string cacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "minecraft-catalog.json");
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

            if (catalogResponse?.Mobs is null || catalogResponse.Mobs.Count == 0)
            {
                throw new InvalidDataException(
                    "MC-Craft API no devolvió mobs.");
            }

            var downloadedCatalog = catalogResponse.Mobs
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

            if (downloadedCatalog.Length == 0)
            {
                throw new InvalidDataException(
                    "MC-Craft API devolvió un catálogo vacío.");
            }

            var serializedCatalog = JsonSerializer.Serialize(
                downloadedCatalog,
                SerializerOptions);
            await File.WriteAllTextAsync(
                cacheFilePath,
                serializedCatalog,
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
        if (!File.Exists(cacheFilePath))
            return null;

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
            File.Delete(cacheFilePath);
            return null;
        }

        if (cachedCatalog is null || cachedCatalog.Length == 0)
        {
            File.Delete(cacheFilePath);
            return null;
        }

        return cachedCatalog;
    }

    private sealed class MinecraftCatalogResponse
    {
        public List<MinecraftMobItem>? Mobs { get; init; }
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
