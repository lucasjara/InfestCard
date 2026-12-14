using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Witcher;

namespace InfestCard.ViewModels.Albums;

public partial class WitcherAlbumViewModel(
    IWitcherCatalogService witcherCatalogService,
    ICardStorageService cardStorageService,
    ICardImageService? cardImageService = null) : BaseViewModel
{
    public const string AllCategoriesOption = "Todas las categorías";
    private const int PageSize = 9;
    private const int MaximumSelectedCategories = 3;

    [ObservableProperty]
    private ObservableCollection<WitcherAlbumPageData> witcherPages = [];

    public ObservableCollection<WitcherCategoryFilter> AvailableCategories { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private WitcherAlbumItem? selectedWitcherItem;

    private readonly List<WitcherAlbumItem> allWitcher = [];
    private readonly AlbumSearchDebouncer searchDebouncer =
        new(TimeSpan.FromMilliseconds(300));
    private int ownedWitcherCount;
    private int catalogCount;

    private static readonly Dictionary<string, string> CategoryDisplayNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["witcher"] = "Brujo",
            ["main_character"] = "Principal",
            ["secondary_character"] = "Secundario",
            ["sorceress"] = "Hechicera",
            ["monster"] = "Monstruo",
            ["antagonist"] = "Antagonista",
            ["noble"] = "Noble",
            ["soldier"] = "Soldado",
            ["merchant"] = "Mercader"
        };

    public string ProgressLabel =>
        $"{ownedWitcherCount} / {catalogCount} obtenidos";

    public int TotalPages => WitcherPages.Count;

    public string PageLabel =>
        TotalPages > 0 ? $"Página {CurrentPage + 1} de {TotalPages}" : string.Empty;

    public bool CanGoPrevious => CurrentPage > 0;

    public bool CanGoNext => CurrentPage < TotalPages - 1;

    [RelayCommand]
    private void NextPage()
    {
        if (CanGoNext)
        {
            CurrentPage++;
            OnPropertyChanged(nameof(CanGoPrevious));
            OnPropertyChanged(nameof(CanGoNext));
            OnPropertyChanged(nameof(PageLabel));
        }
    }

    [RelayCommand]
    private void PreviousPage()
    {
        if (CanGoPrevious)
        {
            CurrentPage--;
            OnPropertyChanged(nameof(CanGoPrevious));
            OnPropertyChanged(nameof(CanGoNext));
            OnPropertyChanged(nameof(PageLabel));
        }
    }

    [RelayCommand]
    private void SelectWitcher(WitcherAlbumItem? item)
    {
        if (SelectedWitcherItem == item)
            return;

        if (SelectedWitcherItem != null)
            SelectedWitcherItem.IsSelected = false;

        SelectedWitcherItem = item;

        if (SelectedWitcherItem != null)
            SelectedWitcherItem.IsSelected = true;
    }

    public string SelectedCategoryLabel
    {
        get
        {
            var selectedCategories = AvailableCategories
                .Where(c => c.IsSelected)
                .Select(c => c.Category)
                .ToList();

            if (selectedCategories.Contains(AllCategoriesOption))
                return AllCategoriesOption;

            return selectedCategories.Count switch
            {
                0 => "Todas las categorías",
                1 => GetCategoryDisplayName(selectedCategories[0]),
                _ => $"{selectedCategories.Count} categorías seleccionadas"
            };
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnSearchTextChanged(string? value) =>
        _ = searchDebouncer.RunAsync(ApplyFilters);

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        OnPropertyChanged(nameof(HasError));

        try
        {
            var catalog = await witcherCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedWitcher = cards
                .Where(card => string.Equals(
                    card.Type,
                    "witcher3",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedNames = ownedWitcher
                .Select(card => AlbumViewModelHelpers.NormalizeSearchText(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allWitcher.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = AlbumViewModelHelpers.NormalizeSearchText(entry.Name);
                var isOwned = ownedNames.Contains(normalizedName);

                allWitcher.Add(new WitcherAlbumItem
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    NormalizedName = normalizedName,
                    ImageUrl = entry.ImageUrl,
                    Category = entry.Category,
                    IsOwned = isOwned
                });
            }

            ownedWitcherCount = allWitcher.Count(w => w.IsOwned);
            catalogCount = catalog.Count;

            UpdateAvailableCategories();
            ApplyFilters();
            CurrentPage = 0;
            OnPropertyChanged(nameof(ProgressLabel));
            _ = ResolveLocalImagesAsync(allWitcher.ToArray());
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "No se pudo cargar el álbum de Witcher. Revisa tu conexión e inténtalo nuevamente.";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResolveLocalImagesAsync(
        IReadOnlyList<WitcherAlbumItem> items)
    {
        if (cardImageService is null)
            return;

        using var semaphore = new SemaphoreSlim(4);
        var tasks = items
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageUrl))
            .Select(async item =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var path = await cardImageService.GetOrDownloadImageAsync(
                        $"witcher3-{item.Id}",
                        item.ImageUrl);
                    if (path is not null)
                        item.SetLocalImagePath(path);
                }
                catch (Exception exception)
                {
                    System.Diagnostics.Debug.WriteLine(exception);
                }
                finally
                {
                    semaphore.Release();
                }
            });

        await Task.WhenAll(tasks);
    }

    private void UpdateAvailableCategories()
    {
        var selectedCategories = AvailableCategories
            .Where(filter => filter.IsSelected && !string.Equals(
                filter.Category,
                AllCategoriesOption,
                StringComparison.OrdinalIgnoreCase))
            .Select(filter => filter.Category)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var categoryGroups = allWitcher
            .Where(witcher => !string.IsNullOrWhiteSpace(witcher.Category))
            .GroupBy(witcher => witcher.Category)
            .OrderBy(group => group.Min(witcher => witcher.Name), StringComparer.OrdinalIgnoreCase)
            .ToList();

        AvailableCategories.Clear();

        AvailableCategories.Add(new WitcherCategoryFilter
        {
            Category = AllCategoriesOption,
            TotalCount = allWitcher.Count,
            OwnedCount = allWitcher.Count(witcher => witcher.IsOwned)
        });

        foreach (var categoryGroup in categoryGroups)
        {
            var category = categoryGroup.Key;
            var totalCount = categoryGroup.Count();
            var ownedCount = categoryGroup.Count(w => w.IsOwned);

            AvailableCategories.Add(new WitcherCategoryFilter
            {
                Category = category,
                TotalCount = totalCount,
                OwnedCount = ownedCount
            });
        }

        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableCategories,
            selectedCategories,
            filter => filter.Category,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllCategoriesOption,
            MaximumSelectedCategories);

        OnPropertyChanged(nameof(SelectedCategoryLabel));
    }

    public void ApplyCategoryFilters(IEnumerable<string> categories)
    {
        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableCategories,
            categories,
            filter => filter.Category,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllCategoriesOption,
            MaximumSelectedCategories);

        OnPropertyChanged(nameof(SelectedCategoryLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = AlbumViewModelHelpers.NormalizeSearchText(SearchText ?? string.Empty);

        var selectedCategories = AvailableCategories
            .Where(c => c.IsSelected && !string.Equals(
                c.Category,
                AllCategoriesOption,
                StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Category)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var filteredWitcher = allWitcher.Where(item =>
                (search.Length == 0 || item.NormalizedName.Contains(search)) &&
                (selectedCategories.Count == 0 || selectedCategories.Contains(item.Category)))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        WitcherPages = new ObservableCollection<WitcherAlbumPageData>(
            AlbumViewModelHelpers.CreatePages(
                filteredWitcher,
                PageSize,
                pageItems => new WitcherAlbumPageData(pageItems)));

        SelectedWitcherItem = null;

        if (CurrentPage >= WitcherPages.Count)
            CurrentPage = Math.Max(0, WitcherPages.Count - 1);

        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

    private static string GetCategoryDisplayName(string category) =>
        CategoryDisplayNames.TryGetValue(category, out var displayName)
            ? displayName
            : category;

}

public sealed class WitcherAlbumItem : AlbumItemBase
{
    public string Id { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;
}

public sealed class WitcherAlbumPageData
{
    public WitcherAlbumItem?[] Items { get; } = new WitcherAlbumItem?[9];

    public WitcherAlbumPageData(WitcherAlbumItem?[] items)
    {
        for (var i = 0; i < items.Length && i < Items.Length; i++)
            Items[i] = items[i];
    }
}
