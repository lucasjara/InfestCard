using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.DragonBall;

namespace InfestCard.ViewModels.Albums;

public partial class DragonBallAlbumViewModel(
    IDragonBallCatalogService dragonBallCatalogService,
    ICardStorageService cardStorageService) : BaseViewModel
{
    private const int PageSize = 9;

    public ObservableCollection<DragonBallAlbumPageData> DragonBallPages { get; } = [];
    public ObservableCollection<DragonBallRaceFilter> AvailableRaces { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private DragonBallAlbumItem? selectedDragonBallItem;

    private readonly List<DragonBallAlbumItem> allDragonBall = [];
    private CancellationTokenSource _searchDebounceCts = new();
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

            if (selectedRaces.Contains("Todas las razas"))
                return "Todas las razas";

            return selectedRaces.Count switch
            {
                0 => "Todas las razas",
                1 => selectedRaces[0],
                _ => $"{selectedRaces.Count} razas seleccionadas"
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
            var catalog = await dragonBallCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedDragonBall = cards
                .Where(card => string.Equals(
                    card.Type,
                    "dragonball",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedNames = ownedDragonBall
                .Select(card => NormalizeName(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allDragonBall.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = NormalizeName(entry.Name);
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

        // Opción especial "Todas las razas" al principio
        AvailableRaces.Add(new DragonBallRaceFilter
        {
            Race = "Todas las razas",
            TotalCount = allDragonBall.Count,
            OwnedCount = allDragonBall.Count(d => d.IsOwned),
            IsSelected = selectedRaces.Contains("Todas las razas") || selectedRaces.Count == 0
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
                OwnedCount = ownedCount,
                IsSelected = selectedRaces.Contains(race)
            });
        }

        if (!AvailableRaces.Any(filter => filter.IsSelected) &&
            AvailableRaces.Count > 0)
        {
            AvailableRaces[0].IsSelected = true;
        }

        OnPropertyChanged(nameof(SelectedRaceLabel));
    }

    public void ApplyRaceFilters(IEnumerable<string> races)
    {
        var availableRaceNames = AvailableRaces
            .Select(filter => filter.Race)
            .ToHashSet(StringComparer.Ordinal);
        var racesList = races
            .Where(availableRaceNames.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Si "Todas las razas" está seleccionada, solo dejar esa opción
        if (racesList.Contains("Todas las razas"))
        {
            racesList = new List<string> { "Todas las razas" };
        }

        if (racesList.Count == 0 && AvailableRaces.Count > 0)
            racesList.Add(AvailableRaces[0].Race);

        foreach (var filter in AvailableRaces)
        {
            filter.IsSelected = racesList.Contains(filter.Race);
        }

        OnPropertyChanged(nameof(SelectedRaceLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = NormalizeName(SearchText ?? string.Empty);

        var selectedRaces = AvailableRaces
            .Where(r => r.IsSelected && r.Race != "Todas las razas")
            .Select(r => r.Race)
            .ToHashSet();

        var filteredDragonBall = allDragonBall.Where(item =>
            (search.Length == 0 || item.NormalizedName.Contains(search)) &&
            (selectedRaces.Count == 0 || selectedRaces.Contains(item.Race)))
            .OrderBy(p => p.Id)
            .ToList();

        DragonBallPages.Clear();

        SelectedDragonBallItem = null;

        for (var i = 0; i < filteredDragonBall.Count; i += PageSize)
        {
            var pageItems = new DragonBallAlbumItem?[PageSize];
            for (var j = 0; j < PageSize && (i + j) < filteredDragonBall.Count; j++)
                pageItems[j] = filteredDragonBall[i + j];

            DragonBallPages.Add(new DragonBallAlbumPageData(pageItems));
        }

        if (CurrentPage >= DragonBallPages.Count)
            CurrentPage = Math.Max(0, DragonBallPages.Count - 1);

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

public sealed class DragonBallAlbumItem
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string NormalizedName { get; init; } = string.Empty;

    public string DisplayName => IsOwned ? Name : "???";

    public string ImageUrl { get; init; } = string.Empty;

    public bool IsOwned { get; init; }

    public string Race { get; init; } = string.Empty;

    public bool IsSelected { get; set; }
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
