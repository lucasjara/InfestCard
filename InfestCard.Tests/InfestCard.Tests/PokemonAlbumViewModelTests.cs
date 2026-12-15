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
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 25, Name = "pikachu" },
                new PokemonCatalogEntry { Id = 4, Name = "charmander" }
            ],
            [
                new Card
                {
                    Id = "pokemon-25",
                    Type = "pokemon",
                    Name = "Carta escaneada"
                }
            ]);

        await viewModel.LoadCommand.ExecuteAsync(null);

        var pokemon = GetPokemon(viewModel);
        Assert.Equal(2, pokemon.Count);
        Assert.True(pokemon.Single(item => item.Id == 25).IsOwned);
        Assert.False(pokemon.Single(item => item.Id == 4).IsOwned);
        Assert.Equal("???", pokemon.Single(item => item.Id == 4).DisplayName);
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
        await Task.Delay(TimeSpan.FromMilliseconds(350));

        Assert.Equal("pikachu", Assert.Single(GetPokemon(viewModel)).Name);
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

        var pokemon = GetPokemon(viewModel);
        Assert.Equal(2, pokemon.Count);
        Assert.True(pokemon.Single(item => item.Id == 252).IsOwned);
        Assert.False(pokemon.Single(item => item.Id == 253).IsOwned);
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

        Assert.Equal(155, Assert.Single(GetPokemon(viewModel)).Id);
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
        Assert.All(GetPokemon(viewModel), pokemon => Assert.False(pokemon.IsOwned));

        viewModel.ApplyGenerationFilters([]);

        Assert.Single(
            viewModel.AvailableGenerations,
            generation => generation.IsSelected);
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

    [Fact]
    public async Task SelectPokemon_NavigatesToDetailOnlyForOwnedPokemon()
    {
        var navigationService = new TestAppNavigationService();
        var viewModel = CreateViewModel(
            [
                new PokemonCatalogEntry { Id = 25, Name = "pikachu" },
                new PokemonCatalogEntry { Id = 4, Name = "charmander" }
            ],
            [new Card { Id = "pokemon-25", Type = "pokemon", Name = "Pikachu" }],
            navigationService);

        await viewModel.LoadCommand.ExecuteAsync(null);
        var pokemon = GetPokemon(viewModel);

        await viewModel.SelectPokemonCommand.ExecuteAsync(
            pokemon.Single(item => item.Id == 25));
        await viewModel.SelectPokemonCommand.ExecuteAsync(
            pokemon.Single(item => item.Id == 4));

        Assert.Equal([25], navigationService.PokemonDetailIds);
    }

    [Fact]
    public async Task LoadAsync_ResolvesLocalImagePathFromCardImageService()
    {
        var imageService = new TestCardImageService();
        var viewModel = new PokemonAlbumViewModel(
            new TestPokemonCatalogService(
            [
                new PokemonCatalogEntry
                {
                    Id = 25,
                    Name = "pikachu",
                    ImageUrl = "https://example.com/pikachu.png"
                }
            ]),
            new TestCardStorageService([]),
            new TestAppNavigationService(),
            imageService);

        await viewModel.LoadCommand.ExecuteAsync(null);
        await Task.Delay(TimeSpan.FromMilliseconds(100));

        var item = Assert.Single(GetPokemon(viewModel));
        Assert.Equal("local-pokemon-25.img", item.DisplayImageUrl);
        Assert.Equal("local-pokemon-25.img", item.LocalImagePath);
    }

    private static PokemonAlbumViewModel CreateViewModel(
        IReadOnlyList<PokemonCatalogEntry> catalog,
        Card[] cards,
        TestAppNavigationService? navigationService = null) =>
        new(
            new TestPokemonCatalogService(catalog),
            new TestCardStorageService(cards),
            navigationService ?? new TestAppNavigationService());

    private static IReadOnlyList<PokemonAlbumItem> GetPokemon(
        PokemonAlbumViewModel viewModel) =>
        viewModel.PokemonPages
            .SelectMany(page => page.Items)
            .OfType<PokemonAlbumItem>()
            .ToArray();

    private sealed class TestCardImageService : ICardImageService
    {
        public Task<Card> PrepareImageAsync(
            Card card,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(card);

        public Task<string?> GetOrDownloadImageAsync(
            string key,
            string imageUrl,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>($"local-{key}.img");
    }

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

    private sealed class TestAppNavigationService : IAppNavigationService
    {
        public List<int> PokemonDetailIds { get; } = [];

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
            CancellationToken cancellationToken = default)
        {
            PokemonDetailIds.Add(pokemonId);
            return Task.CompletedTask;
        }
    }
}
