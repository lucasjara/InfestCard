using InfestCard.Models;
using InfestCard.Services.Interfaces.Pokemon;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Tests;

public class PokemonDetailViewModelTests
{
    [Fact]
    public async Task LoadAsync_FetchesAndExposesCompletePokemonDetail()
    {
        var detail = new PokemonDetail
        {
            Id = 25,
            Name = "pikachu",
            Height = 4,
            Weight = 60,
            RawJson = "{\"id\":25,\"name\":\"pikachu\"}",
            Types = [new PokemonTypeInfo { Name = "electric", Slot = 1 }],
            Stats = [new PokemonStatInfo { Name = "speed", BaseStat = 90 }],
            Abilities = [new PokemonAbilityInfo { Name = "static" }]
        };
        var detailService = new TestPokemonDetailService(detail);
        var viewModel = new PokemonDetailViewModel(detailService);

        await viewModel.LoadCommand.ExecuteAsync(25);

        var loadedPokemon = Assert.IsType<PokemonDetail>(viewModel.Pokemon);
        Assert.Equal(25, detailService.RequestedPokemonId);
        Assert.Same(detail, loadedPokemon);
        Assert.Equal("{\"id\":25,\"name\":\"pikachu\"}", viewModel.RawJson);
        Assert.Contains("m", viewModel.HeightLabel);
        Assert.Contains("kg", viewModel.WeightLabel);
        Assert.Equal("Electric", viewModel.TypesLabel);
        Assert.Single(loadedPokemon.Stats);
        Assert.Single(loadedPokemon.Abilities);
    }

    [Fact]
    public async Task ToggleImageCommand_SwitchesBetweenArtworkAndPixelArt()
    {
        var detail = new PokemonDetail
        {
            Id = 25,
            Name = "pikachu",
            ImageUrl = "https://example.com/artwork.png",
            PixelArtUrl = "https://example.com/pixel.png"
        };
        var viewModel = new PokemonDetailViewModel(new TestPokemonDetailService(detail));
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        await viewModel.LoadCommand.ExecuteAsync(25);
        Assert.Equal(detail.ImageUrl, viewModel.CurrentImageUrl);

        changedProperties.Clear();
        viewModel.ToggleImageCommand.Execute(null);

        Assert.True(viewModel.IsPixelArt);
        Assert.Equal(detail.PixelArtUrl, viewModel.CurrentImageUrl);
        Assert.Contains(nameof(PokemonDetailViewModel.CurrentImageUrl), changedProperties);

        changedProperties.Clear();
        viewModel.ToggleImageCommand.Execute(null);

        Assert.False(viewModel.IsPixelArt);
        Assert.Equal(detail.ImageUrl, viewModel.CurrentImageUrl);
        Assert.Contains(nameof(PokemonDetailViewModel.CurrentImageUrl), changedProperties);
    }

    private sealed class TestPokemonDetailService(PokemonDetail detail)
        : IPokemonDetailService
    {
        public int? RequestedPokemonId { get; private set; }

        public Task<PokemonDetail?> GetPokemonDetailAsync(
            int pokemonId,
            CancellationToken cancellationToken = default)
        {
            RequestedPokemonId = pokemonId;
            return Task.FromResult<PokemonDetail?>(detail);
        }
    }
}
