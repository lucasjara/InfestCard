using System.Text.Json;
using InfestCard.Models;
using InfestCard.Services.Interfaces.Pokemon;
using Microsoft.Maui.Storage;

namespace InfestCard.Services.Implementations.Pokemon;

public sealed class PokemonCatalogService(HttpClient httpClient) : IPokemonCatalogService
{
    private const int NationalPokedexCount = 1025;
    private const string SpeciesEndpoint =
        "https://pokeapi.co/api/v2/pokemon-species?limit=1025";
    private const string ArtworkUrlTemplate =
        "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/other/official-artwork/{0}.png";

    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly string cacheFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "pokemon-catalog.json");
    private readonly string cacheExpiryFilePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "pokemon-catalog.expires");
    private IReadOnlyList<PokemonCatalogEntry>? catalog;

    public async Task<IReadOnlyList<PokemonCatalogEntry>> GetCatalogAsync(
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
                SpeciesEndpoint,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(
                cancellationToken);
            var speciesResponse = await JsonSerializer.DeserializeAsync<SpeciesListResponse>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (speciesResponse?.Results is null ||
                speciesResponse.Results.Count < NationalPokedexCount)
            {
                throw new InvalidDataException(
                    "PokeAPI no devolvió el catálogo completo de especies.");
            }

            var downloadedCatalog = speciesResponse.Results
                .Take(NationalPokedexCount)
                .Select(result =>
                {
                    var id = ParseSpeciesId(result.Url);
                    return new PokemonCatalogEntry
                    {
                        Id = id,
                        Name = result.Name,
                        ImageUrl = string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        ArtworkUrlTemplate,
                            id)
                    };
                })
                .OrderBy(entry => entry.Id)
                .ToArray();

            if (!IsValidCatalog(downloadedCatalog))
            {
                throw new InvalidDataException(
                    "PokeAPI devolvió un catálogo de especies inválido.");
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

    private async Task<PokemonCatalogEntry[]?> TryReadCacheAsync(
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
        PokemonCatalogEntry[]? cachedCatalog;
        try
        {
            cachedCatalog = await JsonSerializer.DeserializeAsync<PokemonCatalogEntry[]>(
                stream,
                SerializerOptions,
                cancellationToken);
        }
        catch (JsonException)
        {
            DeleteCacheFiles();
            return null;
        }

        if (cachedCatalog is null || !IsValidCatalog(cachedCatalog))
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

    private static bool IsValidCatalog(
        IReadOnlyCollection<PokemonCatalogEntry> entries)
    {
        if (entries.Count != NationalPokedexCount)
            return false;

        var seenIds = new bool[NationalPokedexCount + 1];
        foreach (var entry in entries)
        {
            if (entry.Id < 1 ||
                entry.Id > NationalPokedexCount ||
                string.IsNullOrWhiteSpace(entry.Name) ||
                string.IsNullOrWhiteSpace(entry.ImageUrl) ||
                seenIds[entry.Id])
            {
                return false;
            }

            seenIds[entry.Id] = true;
        }

        return true;
    }

    private static int ParseSpeciesId(string url)
    {
        var trimmedUrl = url.TrimEnd('/');
        var lastSlash = trimmedUrl.LastIndexOf('/');
        var idText = lastSlash >= 0
            ? trimmedUrl[(lastSlash + 1)..]
            : trimmedUrl;

        if (!int.TryParse(idText, out var id) ||
            id < 1 ||
            id > NationalPokedexCount)
        {
            throw new InvalidDataException(
                $"PokeAPI devolvió un identificador de especie inválido: '{idText}'.");
        }

        return id;
    }

    private sealed class SpeciesListResponse
    {
        public List<SpeciesListResult>? Results { get; init; }
    }

    private sealed class SpeciesListResult
    {
        public string Name { get; init; } = string.Empty;

        public string Url { get; init; } = string.Empty;
    }
}
