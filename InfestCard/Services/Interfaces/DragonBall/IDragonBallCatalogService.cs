using InfestCard.Models;

namespace InfestCard.Services.Interfaces.DragonBall;

public interface IDragonBallCatalogService
{
    Task<IReadOnlyList<DragonBallCatalogEntry>> GetCatalogAsync(
        CancellationToken cancellationToken = default);
}
