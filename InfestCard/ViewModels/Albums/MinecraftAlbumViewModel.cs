using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Minecraft;

namespace InfestCard.ViewModels.Albums;

public partial class MinecraftAlbumViewModel(
    IMinecraftCatalogService minecraftCatalogService,
    ICardStorageService cardStorageService,
    ICardImageService? cardImageService = null) : BaseViewModel
{
    public const string AllMobTypesOption = "Todos los tipos";
    private const int PageSize = 9;

    [ObservableProperty]
    private ObservableCollection<MinecraftAlbumPageData> minecraftPages = [];

    public ObservableCollection<MinecraftMobFilter> AvailableMobTypes { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private MinecraftAlbumItem? selectedMinecraftItem;

    private readonly List<MinecraftAlbumItem> allMinecraft = [];
    private readonly AlbumSearchDebouncer searchDebouncer =
        new(TimeSpan.FromMilliseconds(300));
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

            if (selectedTypes.Contains(AllMobTypesOption))
                return AllMobTypesOption;

            return selectedTypes.Count switch
            {
                0 => "Todos los tipos",
                1 => selectedTypes[0],
                _ => $"{selectedTypes.Count} tipos seleccionados"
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
            var catalog = await minecraftCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedMinecraft = cards
                .Where(card => string.Equals(
                    card.Type,
                    "minecraft",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedNames = ownedMinecraft
                .Select(card => AlbumViewModelHelpers.NormalizeSearchText(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allMinecraft.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = AlbumViewModelHelpers.NormalizeSearchText(entry.Name);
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
            _ = ResolveLocalImagesAsync(allMinecraft.ToArray());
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

    private async Task ResolveLocalImagesAsync(
        IReadOnlyList<MinecraftAlbumItem> items)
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
                        $"minecraft-{item.Id}",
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

        selectedTypes.RemoveWhere(type => string.Equals(
            type,
            AllMobTypesOption,
            StringComparison.OrdinalIgnoreCase));

        AvailableMobTypes.Add(new MinecraftMobFilter
        {
            MobType = AllMobTypesOption,
            TotalCount = allMinecraft.Count,
            OwnedCount = allMinecraft.Count(minecraft => minecraft.IsOwned)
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
                OwnedCount = ownedCount
            });
        }

        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableMobTypes,
            selectedTypes,
            filter => filter.MobType,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllMobTypesOption);

        OnPropertyChanged(nameof(SelectedMobTypeLabel));
    }

    public void ApplyMobTypeFilters(IEnumerable<string> mobTypes)
    {
        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableMobTypes,
            mobTypes,
            filter => filter.MobType,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllMobTypesOption);

        OnPropertyChanged(nameof(SelectedMobTypeLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = AlbumViewModelHelpers.NormalizeSearchText(SearchText ?? string.Empty);

        var selectedTypes = AvailableMobTypes
            .Where(type => type.IsSelected && !string.Equals(
                type.MobType,
                AllMobTypesOption,
                StringComparison.OrdinalIgnoreCase))
            .Select(type => type.MobType)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var filteredMinecraft = allMinecraft.Where(item =>
                (search.Length == 0 || item.NormalizedName.Contains(search)) &&
                (selectedTypes.Count == 0 || selectedTypes.Contains(item.MobType)))
            .OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        MinecraftPages = new ObservableCollection<MinecraftAlbumPageData>(
            AlbumViewModelHelpers.CreatePages(
                filteredMinecraft,
                PageSize,
                pageItems => new MinecraftAlbumPageData(pageItems)));

        SelectedMinecraftItem = null;

        if (CurrentPage >= MinecraftPages.Count)
            CurrentPage = Math.Max(0, MinecraftPages.Count - 1);

        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

}

public sealed class MinecraftAlbumItem : AlbumItemBase
{
    public string Id { get; init; } = string.Empty;

    public string MobType { get; init; } = string.Empty;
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
