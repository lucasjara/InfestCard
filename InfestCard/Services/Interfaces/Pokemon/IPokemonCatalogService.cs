using InfestCard.Models;

namespace InfestCard.Services.Interfaces.Pokemon;

public interface IPokemonCatalogService
{
    Task<IReadOnlyList<PokemonCatalogEntry>> GetCatalogAsync(
        CancellationToken cancellationToken = default);
}
