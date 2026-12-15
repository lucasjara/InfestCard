using System.Text.Json;
using InfestCard.Models;
using InfestCard.Services.Interfaces.Witcher;
using Microsoft.Maui.Storage;

namespace InfestCard.Services.Implementations.Witcher;

public sealed class WitcherCatalogService(HttpClient httpClient) : IWitcherCatalogService
{
    private const string CharactersEndpoint =
        "https://infest.cl/api/witcher3";

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly string cacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "witcher-catalog.json");
    private readonly string cacheExpiryFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "witcher-catalog.expires");
    private IReadOnlyList<WitcherCatalogEntry>? catalog;

    public async Task<IReadOnlyList<WitcherCatalogEntry>> GetCatalogAsync(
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
                CharactersEndpoint,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(
                cancellationToken);
            var catalogResponse = await JsonSerializer.DeserializeAsync<List<WitcherCharacterItem>>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (catalogResponse is null || catalogResponse.Count == 0)
            {
                throw new InvalidDataException(
                    "La API de Witcher no devolvió personajes.");
            }

            var downloadedCatalog = catalogResponse
                .Select(character => new WitcherCatalogEntry
                {
                    Id = character.Id,
                    Name = character.Name,
                    Category = character.Category,
                    ImageUrl = character.ImageUrl ?? string.Empty
                })
                .Where(entry => !string.IsNullOrWhiteSpace(entry.Name))
                .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (downloadedCatalog.Length == 0)
            {
                throw new InvalidDataException(
                    "La API de Witcher devolvió un catálogo vacío.");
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

    private async Task<WitcherCatalogEntry[]?> TryReadCacheAsync(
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
        WitcherCatalogEntry[]? cachedCatalog;
        try
        {
            cachedCatalog = await JsonSerializer.DeserializeAsync<WitcherCatalogEntry[]>(
                stream,
                SerializerOptions,
                cancellationToken);
        }
        catch (JsonException)
        {
            DeleteCacheFiles();
            return null;
        }

        if (cachedCatalog is null || cachedCatalog.Length == 0)
        {
            DeleteCacheFiles();
            return null;
        }

        return cachedCatalog;
    }

    private void DeleteCacheFiles()
    {
        try { File.Delete(cacheFilePath); } catch (IOException) { }
        try { File.Delete(cacheExpiryFilePath); } catch (IOException) { }
    }

    private sealed class WitcherCharacterItem
    {
        public string Id { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string Category { get; init; } = string.Empty;

        public string? ImageUrl { get; init; }
    }
}
