using System.Collections.ObjectModel;
using InfestCard.Models;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class MinecraftAlbumFiltersPage : ContentPage
{
    private readonly MinecraftAlbumViewModel viewModel;

    public MinecraftAlbumFiltersPage(MinecraftAlbumViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = this;
    }

    public ObservableCollection<MinecraftMobFilter> FilterOptions => viewModel.AvailableMobTypes;

    private void OnMobTypeTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border border && border.BindingContext is MinecraftMobFilter filter)
        {
            AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
                FilterOptions,
                filter,
                option => option.MobType,
                option => option.IsSelected,
                (option, isSelected) => option.IsSelected = isSelected,
                MinecraftAlbumViewModel.AllMobTypesOption);
        }
    }

    private async void OnApplyClicked(object? sender, EventArgs e)
    {
        var selectedTypes = FilterOptions
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.MobType)
            .ToList();

        viewModel.ApplyMobTypeFilters(selectedTypes);

        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        if (FilterOptions.Count > 0)
        {
            AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
                FilterOptions,
                FilterOptions[0],
                option => option.MobType,
                option => option.IsSelected,
                (option, isSelected) => option.IsSelected = isSelected,
                MinecraftAlbumViewModel.AllMobTypesOption);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
