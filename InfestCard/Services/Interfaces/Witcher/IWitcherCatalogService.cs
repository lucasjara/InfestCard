using InfestCard.Models;

namespace InfestCard.Services.Interfaces.Witcher;

public interface IWitcherCatalogService
{
    Task<IReadOnlyList<WitcherCatalogEntry>> GetCatalogAsync(
        CancellationToken cancellationToken = default);
}
