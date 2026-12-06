using System.Text.Json.Serialization;

namespace InfestCard.Models;

public sealed class PokemonDetail
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Height { get; init; }

    public int Weight { get; init; }

    public string? ImageUrl { get; init; }

    public string RawJson { get; init; } = string.Empty;

    public List<PokemonTypeInfo> Types { get; init; } = [];

    public List<PokemonStatInfo> Stats { get; init; } = [];

    public List<PokemonAbilityInfo> Abilities { get; init; } = [];
}

public sealed class PokemonTypeInfo
{
    public string Name { get; init; } = string.Empty;

    public int Slot { get; init; }
}

public sealed class PokemonStatInfo
{
    public string Name { get; init; } = string.Empty;

    public int BaseStat { get; init; }

    public int Effort { get; init; }
}

public sealed class PokemonAbilityInfo
{
    public string Name { get; init; } = string.Empty;

    public bool IsHidden { get; init; }
}
