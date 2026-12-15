using InfestCard.Models;

namespace InfestCard.Services.Interfaces.Minecraft;

public interface IMinecraftCatalogService
{
    Task<IReadOnlyList<MinecraftCatalogEntry>> GetCatalogAsync(
        CancellationToken cancellationToken = default);
}
