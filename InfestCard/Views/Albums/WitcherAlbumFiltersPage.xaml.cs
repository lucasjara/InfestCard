using System.Collections.ObjectModel;
using InfestCard.Models;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class WitcherAlbumFiltersPage : ContentPage
{
    private readonly WitcherAlbumViewModel viewModel;

    public WitcherAlbumFiltersPage(WitcherAlbumViewModel viewModel)
    {
        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = this;
    }

    public ObservableCollection<WitcherCategoryFilter> FilterOptions => viewModel.AvailableCategories;

    private void OnCategoryTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Border border ||
            border.BindingContext is not WitcherCategoryFilter filter)
        {
            return;
        }

        AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
            FilterOptions,
            filter,
            option => option.Category,
            option => option.IsSelected,
            (option, isSelected) => option.IsSelected = isSelected,
            WitcherAlbumViewModel.AllCategoriesOption,
            maximumSelections: 3);
    }

    private async void OnApplyClicked(object? sender, EventArgs e)
    {
        var selectedCategories = FilterOptions
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Category)
            .ToList();

        viewModel.ApplyCategoryFilters(selectedCategories);

        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        var allCategories = FilterOptions.FirstOrDefault(option =>
            string.Equals(
                option.Category,
                WitcherAlbumViewModel.AllCategoriesOption,
                StringComparison.OrdinalIgnoreCase));
        if (allCategories is not null)
        {
            AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
                FilterOptions,
                allCategories,
                option => option.Category,
                option => option.IsSelected,
                (option, isSelected) => option.IsSelected = isSelected,
                WitcherAlbumViewModel.AllCategoriesOption,
                maximumSelections: 3);
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
