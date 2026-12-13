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
        if (sender is Border border && border.BindingContext is WitcherCategoryFilter filter)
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
        var selectedCategories = FilterOptions
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Category)
            .ToList();

        viewModel.ApplyCategoryFilters(selectedCategories);

        await Navigation.PopModalAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        foreach (var filter in FilterOptions)
            filter.IsSelected = false;

        if (FilterOptions.Count > 0)
            FilterOptions[0].IsSelected = true;
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
