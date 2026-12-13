using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Witcher;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Tests;

public class WitcherAlbumViewModelTests
{
    [Fact]
    public async Task ApplyCategoryFilters_SpecificCategoryOverridesAllCategories()
    {
        var viewModel = CreateViewModel(
        [
            new WitcherCatalogEntry { Id = "geralt", Name = "Geralt", Category = "witcher" },
            new WitcherCatalogEntry { Id = "yennefer", Name = "Yennefer", Category = "sorceress" },
            new WitcherCatalogEntry { Id = "leshen", Name = "Leshen", Category = "monster" }
        ]);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyCategoryFilters(
            [WitcherAlbumViewModel.AllCategoriesOption, "witcher"]);

        var visibleCharacters = GetCharacters(viewModel);
        Assert.Equal("Geralt", Assert.Single(visibleCharacters).Name);
        var selectedCategory = Assert.Single(
            viewModel.AvailableCategories,
            category => category.IsSelected &&
                category.Category != WitcherAlbumViewModel.AllCategoriesOption);
        Assert.Equal("witcher", selectedCategory.Category);
        Assert.False(viewModel.AvailableCategories.Single(category =>
            category.Category == WitcherAlbumViewModel.AllCategoriesOption).IsSelected);
    }

    [Fact]
    public async Task ApplyCategoryFilters_AllCategoriesShowsEntireCatalog()
    {
        var viewModel = CreateViewModel(
        [
            new WitcherCatalogEntry { Id = "geralt", Name = "Geralt", Category = "witcher" },
            new WitcherCatalogEntry { Id = "yennefer", Name = "Yennefer", Category = "sorceress" }
        ]);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyCategoryFilters([WitcherAlbumViewModel.AllCategoriesOption]);

        Assert.Equal(2, GetCharacters(viewModel).Count);
        Assert.True(viewModel.AvailableCategories.Single(category =>
            category.Category == WitcherAlbumViewModel.AllCategoriesOption).IsSelected);
    }

    private static WitcherAlbumViewModel CreateViewModel(
        IReadOnlyList<WitcherCatalogEntry> catalog) =>
        new(new TestWitcherCatalogService(catalog), new TestCardStorageService());

    private static IReadOnlyList<WitcherAlbumItem> GetCharacters(
        WitcherAlbumViewModel viewModel) =>
        viewModel.WitcherPages
            .SelectMany(page => page.Items)
            .OfType<WitcherAlbumItem>()
            .ToArray();

    private sealed class TestWitcherCatalogService(
        IReadOnlyList<WitcherCatalogEntry> catalog) : IWitcherCatalogService
    {
        public Task<IReadOnlyList<WitcherCatalogEntry>> GetCatalogAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(catalog);
    }

    private sealed class TestCardStorageService : ICardStorageService
    {
        public Task<IReadOnlyList<Card>> GetCardsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Card>>([]);

        public Task<Card?> GetCardByIdAsync(
            string id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<Card?>(null);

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
}
