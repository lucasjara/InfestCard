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
        Assert.Equal("Pikachu", viewModel.PokemonName);
        Assert.Contains("m", viewModel.HeightLabel);
        Assert.Contains("kg", viewModel.WeightLabel);
        Assert.Equal("Electric", viewModel.TypesLabel);
        Assert.Single(loadedPokemon.Stats);
        Assert.Single(loadedPokemon.Abilities);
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
