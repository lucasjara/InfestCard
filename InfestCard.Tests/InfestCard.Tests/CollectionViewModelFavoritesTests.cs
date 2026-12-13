using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.ViewModels;

namespace InfestCard.Tests;

public class CollectionViewModelFavoritesTests
{
    [Fact]
    public void ApplyTypeFilters_FiltersToFavoritesOnly()
    {
        var viewModel = CreateViewModel(
            new Card { Id = "favorite", Type = "pokemon", IsFavorite = true },
            new Card { Id = "regular", Type = "pokemon" });

        viewModel.ApplyTypeFilters([], showFavoritesOnly: true);

        Assert.Equal("favorite", Assert.Single(viewModel.FilteredCards).Id);
        Assert.Equal("Solo favoritas", viewModel.SelectedTypeLabel);
        Assert.True(viewModel.HasActiveFilters);
    }

    [Fact]
    public void ApplyTypeFilters_CombinesFavoriteAndCategoryFilters()
    {
        var viewModel = CreateViewModel(
            new Card { Id = "favorite-pokemon", Type = "pokemon", IsFavorite = true },
            new Card { Id = "regular-pokemon", Type = "pokemon" },
            new Card { Id = "favorite-star-wars", Type = "starwars", IsFavorite = true });

        viewModel.ApplyTypeFilters(["pokemon"], showFavoritesOnly: true);

        Assert.Equal(
            "favorite-pokemon",
            Assert.Single(viewModel.FilteredCards).Id);
        Assert.Equal("Pokémon · favoritas", viewModel.SelectedTypeLabel);
    }

    private static CollectionViewModel CreateViewModel(params Card[] cards)
    {
        return new CollectionViewModel(
            new TestCardStorageService(cards),
            new TestAppNavigationService());
    }

    private sealed class TestCardStorageService(Card[] cards) : ICardStorageService
    {
        public Task<IReadOnlyList<Card>> GetCardsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Card>>(cards);

        public Task<Card?> GetCardByIdAsync(
            string id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(cards.FirstOrDefault(card => card.Id == id));

        public Task SaveCardAsync(
            Card card,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SetFavoriteAsync(
            string id,
            bool isFavorite,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteCardAsync(
            string id,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class TestAppNavigationService : IAppNavigationService
    {
        public Task NavigateToScannerAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task CloseScannerAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToCardDetailAsync(
            Card card,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateBackToCollectionAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToQrAsync(
            Card card,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToAlbumsAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToPokemonAlbumAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToDragonBallAlbumAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToMinecraftAlbumAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToWitcherAlbumAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task NavigateToPokemonDetailAsync(
            int pokemonId,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
