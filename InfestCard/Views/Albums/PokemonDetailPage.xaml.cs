using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class PokemonDetailPage : ContentPage
{
    private readonly int pokemonId;
    private bool hasLoaded;

    public PokemonDetailPage(PokemonDetailViewModel viewModel, int pokemonId)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.pokemonId = pokemonId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (hasLoaded)
            return;

        hasLoaded = true;

        try
        {
            await ViewModel.LoadCommand.ExecuteAsync(pokemonId);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
        }
    }

    private PokemonDetailViewModel ViewModel =>
        (PokemonDetailViewModel)BindingContext;
}
