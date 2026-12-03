namespace InfestCard.Models;

public sealed class PokemonCatalogEntry
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string ImageUrl { get; init; } = string.Empty;
}
