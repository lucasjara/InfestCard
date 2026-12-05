using System.Text.Json;
using InfestCard.Models;
using InfestCard.Services.Interfaces.DragonBall;
using Microsoft.Maui.Storage;

namespace InfestCard.Services.Implementations.DragonBall;

public sealed class DragonBallCatalogService(HttpClient httpClient) : IDragonBallCatalogService
{
    private const string CharactersEndpoint =
        "https://dragonball-api.com/api/characters?limit=100";

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly string cacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "dragonball-catalog.json");
    private IReadOnlyList<DragonBallCatalogEntry>? catalog;

    public async Task<IReadOnlyList<DragonBallCatalogEntry>> GetCatalogAsync(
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
            var catalogResponse = await JsonSerializer.DeserializeAsync<DragonBallCatalogResponse>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (catalogResponse?.Items is null || catalogResponse.Items.Count == 0)
            {
                throw new InvalidDataException(
                    "Dragon Ball API no devolvió personajes.");
            }

            var downloadedCatalog = catalogResponse.Items
                .Select((character, index) => new DragonBallCatalogEntry
                {
                    Id = character.Id,
                    Name = character.Name,
                    Race = character.Race,
                    ImageUrl = character.Image
                })
                .OrderBy(entry => entry.Id)
                .ToArray();

            if (downloadedCatalog.Length == 0)
            {
                throw new InvalidDataException(
                    "Dragon Ball API devolvió un catálogo vacío.");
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

    private async Task<DragonBallCatalogEntry[]?> TryReadCacheAsync(
        CancellationToken cancellationToken)
    {
        if (!File.Exists(cacheFilePath))
            return null;

        await using var stream = File.OpenRead(cacheFilePath);
        DragonBallCatalogEntry[]? cachedCatalog;
        try
        {
            cachedCatalog = await JsonSerializer.DeserializeAsync<DragonBallCatalogEntry[]>(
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

    private sealed class DragonBallCatalogResponse
    {
        public List<DragonBallCharacterItem>? Items { get; init; }
    }

    private sealed class DragonBallCharacterItem
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string Race { get; init; } = string.Empty;

        public string Image { get; init; } = string.Empty;
    }
}
