using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.DragonBall;

namespace InfestCard.ViewModels.Albums;

public partial class DragonBallAlbumViewModel(
    IDragonBallCatalogService dragonBallCatalogService,
    ICardStorageService cardStorageService,
    ICardImageService? cardImageService = null) : BaseViewModel
{
    public const string AllRacesOption = "Todas las razas";
    public const int MaximumSelectedRaces = 3;
    private const int PageSize = 9;

    [ObservableProperty]
    private ObservableCollection<DragonBallAlbumPageData> dragonBallPages = [];

    public ObservableCollection<DragonBallRaceFilter> AvailableRaces { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private DragonBallAlbumItem? selectedDragonBallItem;

    private readonly List<DragonBallAlbumItem> allDragonBall = [];
    private readonly AlbumSearchDebouncer searchDebouncer =
        new(TimeSpan.FromMilliseconds(300));
    private int ownedDragonBallCount;
    private int catalogCount;

    public string ProgressLabel =>
        $"{ownedDragonBallCount} / {catalogCount} obtenidos";

    public int TotalPages => DragonBallPages.Count;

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
    private void SelectDragonBall(DragonBallAlbumItem? item)
    {
        if (SelectedDragonBallItem == item)
            return;

        if (SelectedDragonBallItem != null)
            SelectedDragonBallItem.IsSelected = false;

        SelectedDragonBallItem = item;

        if (SelectedDragonBallItem != null)
            SelectedDragonBallItem.IsSelected = true;
    }

    public string SelectedRaceLabel
    {
        get
        {
            var selectedRaces = AvailableRaces
                .Where(r => r.IsSelected)
                .Select(r => r.Race)
                .ToList();

            if (selectedRaces.Contains(AllRacesOption))
                return AllRacesOption;

            return selectedRaces.Count switch
            {
                0 => "Todas las razas",
                1 => selectedRaces[0],
                _ => $"{selectedRaces.Count} razas seleccionadas"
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
            var catalog = await dragonBallCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedDragonBall = cards
                .Where(card => string.Equals(
                    card.Type,
                    "dragonball",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedNames = ownedDragonBall
                .Select(card => AlbumViewModelHelpers.NormalizeSearchText(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allDragonBall.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = AlbumViewModelHelpers.NormalizeSearchText(entry.Name);
                var isOwned = ownedNames.Contains(normalizedName);

                allDragonBall.Add(new DragonBallAlbumItem
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    NormalizedName = normalizedName,
                    ImageUrl = entry.ImageUrl,
                    Race = entry.Race,
                    IsOwned = isOwned
                });
            }

            ownedDragonBallCount = allDragonBall.Count(d => d.IsOwned);
            catalogCount = catalog.Count;

            UpdateAvailableRaces();
            ApplyFilters();
            CurrentPage = 0;
            OnPropertyChanged(nameof(ProgressLabel));
            _ = ResolveLocalImagesAsync(allDragonBall.ToArray());
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "No se pudo cargar el álbum de Dragon Ball. Revisa tu conexión e inténtalo nuevamente.";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResolveLocalImagesAsync(
        IReadOnlyList<DragonBallAlbumItem> items)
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
                        $"dragonball-{item.Id}",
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

    private void UpdateAvailableRaces()
    {
        var selectedRaces = AvailableRaces
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Race)
            .ToHashSet(StringComparer.Ordinal);

        var raceGroups = allDragonBall
            .Where(dragonBall => !string.IsNullOrWhiteSpace(dragonBall.Race))
            .GroupBy(dragonBall => dragonBall.Race)
            .OrderBy(race => race.Min(dragonBall => dragonBall.Id))
            .ToList();

        AvailableRaces.Clear();

        selectedRaces.RemoveWhere(race => string.Equals(
            race,
            AllRacesOption,
            StringComparison.OrdinalIgnoreCase));

        AvailableRaces.Add(new DragonBallRaceFilter
        {
            Race = AllRacesOption,
            TotalCount = allDragonBall.Count,
            OwnedCount = allDragonBall.Count(dragonBall => dragonBall.IsOwned)
        });

        foreach (var raceGroup in raceGroups)
        {
            var race = raceGroup.Key;
            var totalCount = raceGroup.Count();
            var ownedCount = raceGroup.Count(d => d.IsOwned);

            AvailableRaces.Add(new DragonBallRaceFilter
            {
                Race = race,
                TotalCount = totalCount,
                OwnedCount = ownedCount
            });
        }

        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableRaces,
            selectedRaces,
            filter => filter.Race,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllRacesOption,
            MaximumSelectedRaces);

        OnPropertyChanged(nameof(SelectedRaceLabel));
    }

    public void ApplyRaceFilters(IEnumerable<string> races)
    {
        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            AvailableRaces,
            races,
            filter => filter.Race,
            (filter, isSelected) => filter.IsSelected = isSelected,
            AllRacesOption,
            MaximumSelectedRaces);

        OnPropertyChanged(nameof(SelectedRaceLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = AlbumViewModelHelpers.NormalizeSearchText(SearchText ?? string.Empty);

        var selectedRaces = AvailableRaces
            .Where(race => race.IsSelected && !string.Equals(
                race.Race,
                AllRacesOption,
                StringComparison.OrdinalIgnoreCase))
            .Select(race => race.Race)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var filteredDragonBall = allDragonBall.Where(item =>
                (search.Length == 0 || item.NormalizedName.Contains(search)) &&
                (selectedRaces.Count == 0 || selectedRaces.Contains(item.Race)))
            .OrderBy(item => item.Id)
            .ToList();

        DragonBallPages = new ObservableCollection<DragonBallAlbumPageData>(
            AlbumViewModelHelpers.CreatePages(
                filteredDragonBall,
                PageSize,
                pageItems => new DragonBallAlbumPageData(pageItems)));

        SelectedDragonBallItem = null;

        if (CurrentPage >= DragonBallPages.Count)
            CurrentPage = Math.Max(0, DragonBallPages.Count - 1);

        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

}

public sealed class DragonBallAlbumItem : AlbumItemBase
{
    public int Id { get; init; }

    public string Race { get; init; } = string.Empty;
}

public sealed class DragonBallAlbumPageData
{
    public DragonBallAlbumItem?[] Items { get; } = new DragonBallAlbumItem?[9];

    public DragonBallAlbumPageData(DragonBallAlbumItem?[] items)
    {
        for (var i = 0; i < items.Length && i < Items.Length; i++)
            Items[i] = items[i];
    }
}
