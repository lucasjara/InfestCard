using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Witcher;

namespace InfestCard.ViewModels.Albums;

public partial class WitcherAlbumViewModel(
    IWitcherCatalogService witcherCatalogService,
    ICardStorageService cardStorageService) : BaseViewModel
{
    private const int PageSize = 9;

    public ObservableCollection<WitcherAlbumPageData> WitcherPages { get; } = [];
    public ObservableCollection<WitcherCategoryFilter> AvailableCategories { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private WitcherAlbumItem? selectedWitcherItem;

    private readonly List<WitcherAlbumItem> allWitcher = [];
    private CancellationTokenSource _searchDebounceCts = new();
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

            if (selectedCategories.Contains("Todas las categorías"))
                return "Todas las categorías";

            return selectedCategories.Count switch
            {
                0 => "Todas las categorías",
                1 => GetCategoryDisplayName(selectedCategories[0]),
                _ => $"{selectedCategories.Count} categorías seleccionadas"
            };
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnSearchTextChanged(string? value) => _ = ApplyFiltersDebouncedAsync();

    private async Task ApplyFiltersDebouncedAsync()
    {
        _searchDebounceCts.Cancel();
        _searchDebounceCts = new CancellationTokenSource();

        try
        {
            await Task.Delay(300, _searchDebounceCts.Token);
            ApplyFilters();
        }
        catch (OperationCanceledException)
        {
            // Debounce was cancelled, ignore
        }
    }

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
                .Select(card => NormalizeName(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allWitcher.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = NormalizeName(entry.Name);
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

    private void UpdateAvailableCategories()
    {
        var selectedCategories = AvailableCategories
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Category)
            .ToHashSet(StringComparer.Ordinal);

        var categoryGroups = allWitcher
            .Where(witcher => !string.IsNullOrWhiteSpace(witcher.Category))
            .GroupBy(witcher => witcher.Category)
            .OrderBy(group => group.Min(witcher => witcher.Name), StringComparer.OrdinalIgnoreCase)
            .ToList();

        AvailableCategories.Clear();

        // Opción especial "Todas las categorías" al principio
        AvailableCategories.Add(new WitcherCategoryFilter
        {
            Category = "Todas las categorías",
            TotalCount = allWitcher.Count,
            OwnedCount = allWitcher.Count(w => w.IsOwned),
            IsSelected = selectedCategories.Contains("Todas las categorías") || selectedCategories.Count == 0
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
                OwnedCount = ownedCount,
                IsSelected = selectedCategories.Contains(category)
            });
        }

        if (!AvailableCategories.Any(filter => filter.IsSelected) &&
            AvailableCategories.Count > 0)
        {
            AvailableCategories[0].IsSelected = true;
        }

        OnPropertyChanged(nameof(SelectedCategoryLabel));
    }

    public void ApplyCategoryFilters(IEnumerable<string> categories)
    {
        var availableCategoryNames = AvailableCategories
            .Select(filter => filter.Category)
            .ToHashSet(StringComparer.Ordinal);
        var categoriesList = categories
            .Where(availableCategoryNames.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Si "Todas las categorías" está seleccionada, solo dejar esa opción
        if (categoriesList.Contains("Todas las categorías"))
        {
            categoriesList = new List<string> { "Todas las categorías" };
        }

        if (categoriesList.Count == 0 && AvailableCategories.Count > 0)
            categoriesList.Add(AvailableCategories[0].Category);

        foreach (var filter in AvailableCategories)
        {
            filter.IsSelected = categoriesList.Contains(filter.Category);
        }

        OnPropertyChanged(nameof(SelectedCategoryLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = NormalizeName(SearchText ?? string.Empty);

        var selectedCategories = AvailableCategories
            .Where(c => c.IsSelected && c.Category != "Todas las categorías")
            .Select(c => c.Category)
            .ToHashSet();

        var filteredWitcher = allWitcher.Where(item =>
            (search.Length == 0 || item.NormalizedName.Contains(search)) &&
            (selectedCategories.Count == 0 || selectedCategories.Contains(item.Category)))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        WitcherPages.Clear();

        SelectedWitcherItem = null;

        for (var i = 0; i < filteredWitcher.Count; i += PageSize)
        {
            var pageItems = new WitcherAlbumItem?[PageSize];
            for (var j = 0; j < PageSize && (i + j) < filteredWitcher.Count; j++)
                pageItems[j] = filteredWitcher[i + j];

            WitcherPages.Add(new WitcherAlbumPageData(pageItems));
        }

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

    private static string NormalizeName(string name)
    {
        var normalized = name.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) !=
                UnicodeCategory.NonSpacingMark &&
                char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }
}

public sealed class WitcherAlbumItem
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string NormalizedName { get; init; } = string.Empty;

    public string DisplayName => IsOwned ? Name : "???";

    public string ImageUrl { get; init; } = string.Empty;

    public bool IsOwned { get; init; }

    public string Category { get; init; } = string.Empty;

    public bool IsSelected { get; set; }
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
