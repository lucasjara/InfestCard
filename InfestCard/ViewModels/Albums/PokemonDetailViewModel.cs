using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces.Pokemon;

namespace InfestCard.ViewModels.Albums;

public partial class PokemonDetailViewModel(
    IPokemonDetailService pokemonDetailService) : BaseViewModel
{
    [ObservableProperty]
    private PokemonDetail? pokemon;

    private int lastPokemonId;

    [ObservableProperty]
    private string? pokemonName;

    [ObservableProperty]
    private string? pokemonImageUrl;

    [ObservableProperty]
    private string? heightLabel;

    [ObservableProperty]
    private string? weightLabel;

    [ObservableProperty]
    private string typesLabel = string.Empty;

    [ObservableProperty]
    private List<PokemonTypeInfo> pokemonTypes = [];

    [ObservableProperty]
    private List<PokemonStatInfo> pokemonStats = [];

    [ObservableProperty]
    private List<PokemonAbilityInfo> pokemonAbilities = [];

    [ObservableProperty]
    private string? errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    [RelayCommand]
    public async Task LoadAsync(int pokemonId)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        OnPropertyChanged(nameof(HasError));
        lastPokemonId = pokemonId;

        try
        {
            if (pokemonId is < 1 or > 1025)
                throw new ArgumentOutOfRangeException(nameof(pokemonId));

            var detail = await pokemonDetailService.GetPokemonDetailAsync(pokemonId);

            if (detail is null)
            {
                ErrorMessage = "No se pudo cargar la información del Pokémon. Revisa tu conexión e inténtalo nuevamente.";
                OnPropertyChanged(nameof(HasError));
                return;
            }

            Pokemon = detail;
            PokemonName = FormatName(detail.Name);
            PokemonImageUrl = detail.ImageUrl;
            HeightLabel = $"{(detail.Height / 10.0):F1} m";
            WeightLabel = $"{(detail.Weight / 10.0):F1} kg";
            TypesLabel = string.Join(" · ", detail.Types.Select(type => FormatName(type.Name)));
            PokemonTypes = detail.Types;
            PokemonStats = detail.Stats;
            PokemonAbilities = detail.Abilities;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "No se pudo cargar la información del Pokémon. Revisa tu conexión e inténtalo nuevamente.";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RetryLoad()
    {
        if (lastPokemonId > 0)
            await LoadAsync(lastPokemonId);
    }

    private static string FormatName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? string.Empty
            : char.ToUpperInvariant(name[0]) + name[1..];
}
