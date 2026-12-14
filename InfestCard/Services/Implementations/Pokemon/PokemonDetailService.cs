using System.Text.Json;
using System.Text.Json.Serialization;
using InfestCard.Models;
using InfestCard.Services.Interfaces.Pokemon;
using Microsoft.Maui.Storage;

namespace InfestCard.Services.Implementations.Pokemon;

public sealed class PokemonDetailService(HttpClient httpClient) : IPokemonDetailService
{
    private const string DetailEndpoint =
        "https://pokeapi.co/api/v2/pokemon/{0}";

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    private const int MaxCachedDetails = 100;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromDays(7);

    private readonly SemaphoreSlim loadLock = new(1, 1);
    private readonly object cacheLock = new();
    private readonly string cacheDirectory = Path.Combine(
        FileSystem.AppDataDirectory,
        "pokemon-detail-cache");
    private readonly Dictionary<int, PokemonDetail> detailCache = [];
    private readonly Dictionary<int, LinkedListNode<int>> cacheOrderNodes = [];
    private readonly LinkedList<int> cacheOrder = [];

    public async Task<PokemonDetail?> GetPokemonDetailAsync(
        int pokemonId,
        CancellationToken cancellationToken = default)
    {
        if (pokemonId is < 1 or > 1025)
            throw new ArgumentOutOfRangeException(nameof(pokemonId));

        if (TryGetCached(pokemonId, out var cached))
            return cached;

        await loadLock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCached(pokemonId, out var cached2))
                return cached2;

            var cachedFromFile = await TryReadCacheAsync(pokemonId, cancellationToken);
            if (cachedFromFile is not null)
            {
                AddToCache(pokemonId, cachedFromFile);
                return cachedFromFile;
            }

            using var response = await httpClient.GetAsync(
                string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    DetailEndpoint,
                    pokemonId),
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var rawResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var detailResponse = JsonSerializer.Deserialize<PokemonDetailResponse>(
                rawResponse,
                SerializerOptions);

            if (detailResponse is null)
                return null;

            var detail = new PokemonDetail
            {
                Id = detailResponse.Id,
                Name = detailResponse.Name,
                Height = detailResponse.Height,
                Weight = detailResponse.Weight,
                RawJson = rawResponse,
                ImageUrl = detailResponse.Sprites?.Other?.OfficialArtwork?.FrontDefault,
                Types = detailResponse.Types
                    .OrderBy(t => t.Slot)
                    .Select(t => new PokemonTypeInfo
                    {
                        Name = t.Type.Name,
                        Slot = t.Slot
                    })
                    .ToList(),
                Stats = detailResponse.Stats
                    .Select(s => new PokemonStatInfo
                    {
                        Name = s.Stat.Name,
                        BaseStat = s.BaseStat,
                        Effort = s.Effort
                    })
                    .ToList(),
                Abilities = detailResponse.Abilities
                    .Select(a => new PokemonAbilityInfo
                    {
                        Name = a.Ability.Name,
                        IsHidden = a.IsHidden
                    })
                    .ToList()
            };

            await TryWriteCacheAsync(pokemonId, detail, cancellationToken);
            detail.RawJson = string.Empty;
            AddToCache(pokemonId, detail);

            return detail;
        }
        finally
        {
            loadLock.Release();
        }
    }

    private bool TryGetCached(int pokemonId, out PokemonDetail? detail)
    {
        lock (cacheLock)
        {
            if (!detailCache.TryGetValue(pokemonId, out detail))
                return false;

            if (cacheOrderNodes.TryGetValue(pokemonId, out var node))
            {
                cacheOrder.Remove(node);
                cacheOrder.AddFirst(node);
            }

            return true;
        }
    }

    private void AddToCache(int pokemonId, PokemonDetail detail)
    {
        lock (cacheLock)
        {
            detailCache[pokemonId] = detail;

            if (cacheOrderNodes.TryGetValue(pokemonId, out var existingNode))
            {
                cacheOrder.Remove(existingNode);
                cacheOrder.AddFirst(existingNode);
            }
            else
            {
                cacheOrderNodes[pokemonId] = cacheOrder.AddFirst(pokemonId);
            }

            while (detailCache.Count > MaxCachedDetails &&
                   cacheOrder.Last is not null)
            {
                var evictedId = cacheOrder.Last.Value;
                cacheOrder.RemoveLast();
                cacheOrderNodes.Remove(evictedId);
                detailCache.Remove(evictedId);
            }
        }
    }

    private async Task<PokemonDetail?> TryReadCacheAsync(
        int pokemonId,
        CancellationToken cancellationToken)
    {
        var cacheFilePath = GetCacheFilePath(pokemonId);
        if (!File.Exists(cacheFilePath))
            return null;

        if (DateTime.UtcNow - File.GetLastWriteTimeUtc(cacheFilePath) > CacheTtl)
        {
            File.Delete(cacheFilePath);
            return null;
        }

        await using var stream = File.OpenRead(cacheFilePath);
        PokemonDetail? cachedDetail;
        try
        {
            cachedDetail = await JsonSerializer.DeserializeAsync<PokemonDetail>(
                stream,
                SerializerOptions,
                cancellationToken);
        }
        catch (JsonException)
        {
            File.Delete(cacheFilePath);
            return null;
        }

        if (string.IsNullOrWhiteSpace(cachedDetail?.RawJson))
            return null;

        cachedDetail.RawJson = string.Empty;
        return cachedDetail;
    }

    private async Task TryWriteCacheAsync(
        int pokemonId,
        PokemonDetail detail,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Directory.Exists(cacheDirectory))
                Directory.CreateDirectory(cacheDirectory);

            var cacheFilePath = GetCacheFilePath(pokemonId);
            var serializedDetail = JsonSerializer.Serialize(
                detail,
                SerializerOptions);
            await File.WriteAllTextAsync(
                cacheFilePath,
                serializedDetail,
                cancellationToken);
        }
        catch
        {
            // Ignore cache write failures
        }
    }

    private static string GetCacheFilePath(int pokemonId)
    {
        return Path.Combine(
            FileSystem.AppDataDirectory,
            "pokemon-detail-cache",
            $"pokemon-{pokemonId}.json");
    }

    private sealed class PokemonDetailResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; init; }

        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("height")]
        public int Height { get; init; }

        [JsonPropertyName("weight")]
        public int Weight { get; init; }

        [JsonPropertyName("sprites")]
        public PokemonSpritesResponse? Sprites { get; init; }

        [JsonPropertyName("types")]
        public List<PokemonTypeResponse> Types { get; init; } = [];

        [JsonPropertyName("stats")]
        public List<PokemonStatResponse> Stats { get; init; } = [];

        [JsonPropertyName("abilities")]
        public List<PokemonAbilityResponse> Abilities { get; init; } = [];
    }

    private sealed class PokemonSpritesResponse
    {
        [JsonPropertyName("other")]
        public PokemonOtherSpritesResponse? Other { get; init; }
    }

    private sealed class PokemonOtherSpritesResponse
    {
        [JsonPropertyName("official-artwork")]
        public PokemonOfficialArtworkResponse? OfficialArtwork { get; init; }
    }

    private sealed class PokemonOfficialArtworkResponse
    {
        [JsonPropertyName("front_default")]
        public string? FrontDefault { get; init; }
    }

    private sealed class PokemonTypeResponse
    {
        [JsonPropertyName("slot")]
        public int Slot { get; init; }

        [JsonPropertyName("type")]
        public PokemonTypeNameResponse Type { get; init; } = new();
    }

    private sealed class PokemonTypeNameResponse
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;
    }

    private sealed class PokemonStatResponse
    {
        [JsonPropertyName("base_stat")]
        public int BaseStat { get; init; }

        [JsonPropertyName("effort")]
        public int Effort { get; init; }

        [JsonPropertyName("stat")]
        public PokemonStatNameResponse Stat { get; init; } = new();
    }

    private sealed class PokemonStatNameResponse
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;
    }

    private sealed class PokemonAbilityResponse
    {
        [JsonPropertyName("is_hidden")]
        public bool IsHidden { get; init; }

        [JsonPropertyName("ability")]
        public PokemonAbilityNameResponse Ability { get; init; } = new();
    }

    private sealed class PokemonAbilityNameResponse
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;
    }
}
