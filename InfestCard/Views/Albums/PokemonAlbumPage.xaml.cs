using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class PokemonAlbumPage : ContentPage
{
    public PokemonAlbumPage(PokemonAlbumViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public PokemonAlbumViewModel ViewModel =>
        (PokemonAlbumViewModel)BindingContext;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }

    private async void OnOpenFiltersTapped(
        object? sender,
        TappedEventArgs eventArgs)
    {
        try
        {
            var filtersPage = new PokemonAlbumFiltersPage(ViewModel);
            NavigationPage.SetHasNavigationBar(filtersPage, false);
            await Navigation.PushModalAsync(
                new NavigationPage(filtersPage)
                {
                    BarBackgroundColor = Color.FromArgb("#151520"),
                    BarTextColor = Colors.White
                });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[INFESTCard][PokemonAlbumPage] Error al abrir filtros: {ex.Message}");

            await DisplayAlertAsync(
                "Error",
                "No se pudo abrir el selector de filtros.",
                "OK");
        }
    }
}
