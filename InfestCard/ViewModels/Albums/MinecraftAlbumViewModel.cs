using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Minecraft;

namespace InfestCard.ViewModels.Albums;

public partial class MinecraftAlbumViewModel(
    IMinecraftCatalogService minecraftCatalogService,
    ICardStorageService cardStorageService) : BaseViewModel
{
    private const int PageSize = 9;

    public ObservableCollection<MinecraftAlbumPageData> MinecraftPages { get; } = [];
    public ObservableCollection<MinecraftMobFilter> AvailableMobTypes { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private MinecraftAlbumItem? selectedMinecraftItem;

    private readonly List<MinecraftAlbumItem> allMinecraft = [];
    private CancellationTokenSource _searchDebounceCts = new();
    private int ownedMinecraftCount;
    private int catalogCount;

    public string ProgressLabel =>
        $"{ownedMinecraftCount} / {catalogCount} obtenidos";

    public int TotalPages => MinecraftPages.Count;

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
    private void SelectMinecraft(MinecraftAlbumItem? item)
    {
        if (SelectedMinecraftItem == item)
            return;

        if (SelectedMinecraftItem != null)
            SelectedMinecraftItem.IsSelected = false;

        SelectedMinecraftItem = item;

        if (SelectedMinecraftItem != null)
            SelectedMinecraftItem.IsSelected = true;
    }

    public string SelectedMobTypeLabel
    {
        get
        {
            var selectedTypes = AvailableMobTypes
                .Where(t => t.IsSelected)
                .Select(t => t.MobType)
                .ToList();

            if (selectedTypes.Contains("Todos los tipos"))
                return "Todos los tipos";

            return selectedTypes.Count switch
            {
                0 => "Todos los tipos",
                1 => selectedTypes[0],
                _ => $"{selectedTypes.Count} tipos seleccionados"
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
            var catalog = await minecraftCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedMinecraft = cards
                .Where(card => string.Equals(
                    card.Type,
                    "minecraft",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedNames = ownedMinecraft
                .Select(card => NormalizeName(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allMinecraft.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = NormalizeName(entry.Name);
                var isOwned = ownedNames.Contains(normalizedName);

                allMinecraft.Add(new MinecraftAlbumItem
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    NormalizedName = normalizedName,
                    ImageUrl = entry.ImageUrl,
                    MobType = entry.Type,
                    IsOwned = isOwned
                });
            }

            ownedMinecraftCount = allMinecraft.Count(m => m.IsOwned);
            catalogCount = catalog.Count;

            UpdateAvailableMobTypes();
            ApplyFilters();
            CurrentPage = 0;
            OnPropertyChanged(nameof(ProgressLabel));
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "No se pudo cargar el álbum de Minecraft. Revisa tu conexión e inténtalo nuevamente.";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateAvailableMobTypes()
    {
        var selectedTypes = AvailableMobTypes
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.MobType)
            .ToHashSet(StringComparer.Ordinal);

        var typeGroups = allMinecraft
            .Where(minecraft => !string.IsNullOrWhiteSpace(minecraft.MobType))
            .GroupBy(minecraft => minecraft.MobType)
            .OrderBy(type => type.First().Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        AvailableMobTypes.Clear();

        // Opción especial "Todos los tipos" al principio
        AvailableMobTypes.Add(new MinecraftMobFilter
        {
            MobType = "Todos los tipos",
            TotalCount = allMinecraft.Count,
            OwnedCount = allMinecraft.Count(m => m.IsOwned),
            IsSelected = selectedTypes.Contains("Todos los tipos") || selectedTypes.Count == 0
        });

        foreach (var typeGroup in typeGroups)
        {
            var type = typeGroup.Key;
            var totalCount = typeGroup.Count();
            var ownedCount = typeGroup.Count(m => m.IsOwned);

            AvailableMobTypes.Add(new MinecraftMobFilter
            {
                MobType = type,
                TotalCount = totalCount,
                OwnedCount = ownedCount,
                IsSelected = selectedTypes.Contains(type)
            });
        }

        if (!AvailableMobTypes.Any(filter => filter.IsSelected) &&
            AvailableMobTypes.Count > 0)
        {
            AvailableMobTypes[0].IsSelected = true;
        }

        OnPropertyChanged(nameof(SelectedMobTypeLabel));
    }

    public void ApplyMobTypeFilters(IEnumerable<string> mobTypes)
    {
        var availableTypeNames = AvailableMobTypes
            .Select(filter => filter.MobType)
            .ToHashSet(StringComparer.Ordinal);
        var typesList = mobTypes
            .Where(availableTypeNames.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Si "Todos los tipos" está seleccionada, solo dejar esa opción
        if (typesList.Contains("Todos los tipos"))
        {
            typesList = new List<string> { "Todos los tipos" };
        }

        if (typesList.Count == 0 && AvailableMobTypes.Count > 0)
            typesList.Add(AvailableMobTypes[0].MobType);

        foreach (var filter in AvailableMobTypes)
        {
            filter.IsSelected = typesList.Contains(filter.MobType);
        }

        OnPropertyChanged(nameof(SelectedMobTypeLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = NormalizeName(SearchText ?? string.Empty);

        var selectedTypes = AvailableMobTypes
            .Where(t => t.IsSelected && t.MobType != "Todos los tipos")
            .Select(t => t.MobType)
            .ToHashSet();

        var filteredMinecraft = allMinecraft.Where(item =>
            (search.Length == 0 || item.NormalizedName.Contains(search)) &&
            (selectedTypes.Count == 0 || selectedTypes.Contains(item.MobType)))
            .OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        MinecraftPages.Clear();

        SelectedMinecraftItem = null;

        for (var i = 0; i < filteredMinecraft.Count; i += PageSize)
        {
            var pageItems = new MinecraftAlbumItem?[PageSize];
            for (var j = 0; j < PageSize && (i + j) < filteredMinecraft.Count; j++)
                pageItems[j] = filteredMinecraft[i + j];

            MinecraftPages.Add(new MinecraftAlbumPageData(pageItems));
        }

        if (CurrentPage >= MinecraftPages.Count)
            CurrentPage = Math.Max(0, MinecraftPages.Count - 1);

        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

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

public sealed class MinecraftAlbumItem
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string NormalizedName { get; init; } = string.Empty;

    public string DisplayName => IsOwned ? Name : "???";

    public string ImageUrl { get; init; } = string.Empty;

    public bool IsOwned { get; init; }

    public string MobType { get; init; } = string.Empty;

    public bool IsSelected { get; set; }
}

public sealed class MinecraftAlbumPageData
{
    public MinecraftAlbumItem?[] Items { get; } = new MinecraftAlbumItem?[9];

    public MinecraftAlbumPageData(MinecraftAlbumItem?[] items)
    {
        for (var i = 0; i < items.Length && i < Items.Length; i++)
            Items[i] = items[i];
    }
}
