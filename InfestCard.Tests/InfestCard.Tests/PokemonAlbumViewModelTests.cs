using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Pokemon;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Tests;

public class PokemonAlbumViewModelTests
{
    [Fact]
    public async Task LoadAsync_MatchesCardsUsingPokemonIdPrefix()
    {
        var viewModel = new PokemonAlbumViewModel(
            new TestPokemonCatalogService(
            [
                new PokemonCatalogEntry { Id = 25, Name = "pikachu" },
                new PokemonCatalogEntry { Id = 4, Name = "charmander" }
            ]),
            new TestCardStorageService(
            [
                new Card
                {
                    Id = "pokemon-25",
                    Type = "pokemon",
                    Name = "Carta escaneada"
                }
            ]));

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.Pokemon.Count);
        Assert.True(viewModel.Pokemon.Single(pokemon => pokemon.Id == 25).IsOwned);
        Assert.False(viewModel.Pokemon.Single(pokemon => pokemon.Id == 4).IsOwned);
        Assert.Equal("???", viewModel.Pokemon.Single(pokemon => pokemon.Id == 4).DisplayName);
        Assert.Equal("1 / 2 obtenidos", viewModel.ProgressLabel);
    }

    [Fact]
    public async Task SearchText_FiltersOwnedPokemonByName()
    {
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 25, Name = "pikachu" },
                new PokemonCatalogEntry { Id = 4, Name = "charmander" }
            ],
            [
                new Card { Id = "pokemon-25", Type = "pokemon", Name = "Pikachu" },
                new Card { Id = "pokemon-4", Type = "pokemon", Name = "Charmander" }
            ]);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.SearchText = "PIKA";

        Assert.Equal("pikachu", Assert.Single(viewModel.Pokemon).Name);
    }

    [Fact]
    public async Task LoadAsync_MatchesGenerationThreeCardWithNumericIdAndName()
    {
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 252, Name = "treecko" },
                new PokemonCatalogEntry { Id = 253, Name = "grovyle" }
            ],
            [
                new Card { Id = "pokemon-252-treecko", Type = "pokemon", Name = "Carta escaneada" }
            ]);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyGenerationFilters(["Generación III"]);

        Assert.Equal(2, viewModel.Pokemon.Count);
        Assert.True(viewModel.Pokemon.Single(pokemon => pokemon.Id == 252).IsOwned);
        Assert.False(viewModel.Pokemon.Single(pokemon => pokemon.Id == 253).IsOwned);
    }

    [Fact]
    public async Task SelectedGeneration_FiltersOwnedPokemonByGeneration()
    {
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 25, Name = "pikachu" },
                new PokemonCatalogEntry { Id = 155, Name = "cyndaquil" }
            ],
            [
                new Card { Id = "pokemon-25", Type = "pokemon", Name = "Pikachu" },
                new Card { Id = "pokemon-155", Type = "pokemon", Name = "Cyndaquil" }
            ]);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyGenerationFilters(["Generación II"]);

        Assert.Equal(155, Assert.Single(viewModel.Pokemon).Id);
    }

    [Fact]
    public async Task ApplyGenerationFilters_LimitsSelectionToThreeAndKeepsOneSelected()
    {
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 1, Name = "bulbasaur" },
                new PokemonCatalogEntry { Id = 152, Name = "chikorita" },
                new PokemonCatalogEntry { Id = 252, Name = "treecko" },
                new PokemonCatalogEntry { Id = 387, Name = "turtwig" }
            ],
            []);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyGenerationFilters(
            ["Generación I", "Generación II", "Generación III", "Generación IV"]);

        Assert.Equal(3, viewModel.AvailableGenerations.Count(generation => generation.IsSelected));
        Assert.All(viewModel.Pokemon, pokemon => Assert.False(pokemon.IsOwned));

        viewModel.ApplyGenerationFilters([]);

        Assert.Single(viewModel.AvailableGenerations.Where(generation => generation.IsSelected));
    }

    [Fact]
    public async Task LoadAsync_PreservesSelectedGenerations()
    {
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 1, Name = "bulbasaur" },
                new PokemonCatalogEntry { Id = 152, Name = "chikorita" },
                new PokemonCatalogEntry { Id = 252, Name = "treecko" },
                new PokemonCatalogEntry { Id = 387, Name = "turtwig" }
            ],
            []);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ApplyGenerationFilters(
            ["Generación I", "Generación II", "Generación III"]);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(
            ["Generación I", "Generación II", "Generación III"],
            viewModel.AvailableGenerations
                .Where(generation => generation.IsSelected)
                .Select(generation => generation.Generation));
    }

    private static PokemonAlbumViewModel CreateViewModel(
        IReadOnlyList<PokemonCatalogEntry> catalog,
        Card[] cards) =>
        new(
            new TestPokemonCatalogService(catalog),
            new TestCardStorageService(cards));

    private sealed class TestPokemonCatalogService(
        IReadOnlyList<PokemonCatalogEntry> catalog) : IPokemonCatalogService
    {
        public Task<IReadOnlyList<PokemonCatalogEntry>> GetCatalogAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(catalog);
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
}
