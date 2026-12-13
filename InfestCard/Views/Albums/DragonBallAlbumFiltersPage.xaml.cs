using System.Collections.ObjectModel;
using InfestCard.Models;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class DragonBallAlbumFiltersPage : ContentPage
{
    private readonly DragonBallAlbumViewModel viewModel;

    public DragonBallAlbumFiltersPage(DragonBallAlbumViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = this;
    }

    public ObservableCollection<DragonBallRaceFilter> FilterOptions => viewModel.AvailableRaces;

    private void OnRaceTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border border && border.BindingContext is DragonBallRaceFilter filter)
        {
            AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
                FilterOptions,
                filter,
                option => option.Race,
                option => option.IsSelected,
                (option, isSelected) => option.IsSelected = isSelected,
                DragonBallAlbumViewModel.AllRacesOption,
                DragonBallAlbumViewModel.MaximumSelectedRaces);
        }
    }

    private async void OnApplyClicked(object? sender, EventArgs e)
    {
        var selectedRaces = FilterOptions
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Race)
            .ToList();

        viewModel.ApplyRaceFilters(selectedRaces);

        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        if (FilterOptions.Count > 0)
        {
            AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
                FilterOptions,
                FilterOptions[0],
                option => option.Race,
                option => option.IsSelected,
                (option, isSelected) => option.IsSelected = isSelected,
                DragonBallAlbumViewModel.AllRacesOption,
                DragonBallAlbumViewModel.MaximumSelectedRaces);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
