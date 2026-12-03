using System.Collections.ObjectModel;
using InfestCard.Models;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class PokemonAlbumFiltersPage : ContentPage
{
    private readonly PokemonAlbumViewModel viewModel;

    public PokemonAlbumFiltersPage(PokemonAlbumViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = this;
    }

    public ObservableCollection<PokemonGenerationFilter> FilterOptions => viewModel.AvailableGenerations;

    private void OnGenerationTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border border && border.BindingContext is PokemonGenerationFilter filter)
        {
            var selectedCount = FilterOptions.Count(f => f.IsSelected);
            if (filter.IsSelected && selectedCount <= 1)
                return;

            if (!filter.IsSelected && selectedCount >= 3)
                return;

            filter.IsSelected = !filter.IsSelected;
        }
    }

    private async void OnApplyClicked(object? sender, EventArgs e)
    {
        var selectedGenerations = FilterOptions
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Generation)
            .ToList();

        viewModel.ApplyGenerationFilters(selectedGenerations);

        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        foreach (var filter in FilterOptions)
            filter.IsSelected = false;

        // Default to first generation
        if (FilterOptions.Count > 0)
            FilterOptions[0].IsSelected = true;
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}