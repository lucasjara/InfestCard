using InfestCard.Models;

namespace InfestCard.Services.Interfaces.Pokemon;

public interface IPokemonDetailService
{
    Task<PokemonDetail?> GetPokemonDetailAsync(
        int pokemonId,
        CancellationToken cancellationToken = default);
}
