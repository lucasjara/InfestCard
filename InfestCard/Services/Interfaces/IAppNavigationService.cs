using InfestCard.Models;

namespace InfestCard.Services.Interfaces;

public interface IAppNavigationService
{
    Task NavigateToScannerAsync(CancellationToken cancellationToken = default);

    Task CloseScannerAsync(CancellationToken cancellationToken = default);

    Task NavigateToCardDetailAsync(Card card, CancellationToken cancellationToken = default);
    Task NavigateBackToCollectionAsync(CancellationToken cancellationToken = default);
    Task NavigateToQrAsync(Card card, CancellationToken cancellationToken = default);
    Task NavigateToAlbumsAsync(CancellationToken cancellationToken = default);
    Task NavigateToPokemonAlbumAsync(CancellationToken cancellationToken = default);
    Task NavigateToDragonBallAlbumAsync(CancellationToken cancellationToken = default);
    Task NavigateToMinecraftAlbumAsync(CancellationToken cancellationToken = default);

    Task NavigateToWitcherAlbumAsync(CancellationToken cancellationToken = default);

    Task NavigateToPokemonDetailAsync(int pokemonId, CancellationToken cancellationToken = default);
}
