using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;

namespace InfestCard.ViewModels;

public partial class CollectionViewModel : BaseViewModel
{
    private readonly ICardStorageService cardStorageService;
    private readonly IAppNavigationService appNavigationService;

    private readonly HashSet<string> selectedTypes =
        new(StringComparer.OrdinalIgnoreCase);

    private bool favoritesOnly;

    public IAsyncRelayCommand RefreshCommand { get; }

    [ObservableProperty]
    private ObservableCollection<Card> cards = [];

    [ObservableProperty]
    private ObservableCollection<Card> filteredCards = [];

    [ObservableProperty]
    private ObservableCollection<CardTypeFilter> availableTypes = [];

    public IReadOnlyCollection<string> SelectedTypes => selectedTypes;

    public bool FavoritesOnly => favoritesOnly;

    public string SelectedTypeLabel
    {
        get
        {
            var categoryLabel = selectedTypes.Count switch
            {
                0 => "Todas las categorías",
                1 => AvailableTypes.FirstOrDefault(
                         x => selectedTypes.Contains(x.Type))?.Label
                     ?? "1 categoría seleccionada",
                _ => $"{selectedTypes.Count} categorías seleccionadas"
            };

            if (!favoritesOnly)
                return categoryLabel;

            return selectedTypes.Count == 0
                ? "Solo favoritas"
                : $"{categoryLabel} · favoritas";
        }
    }

    public bool HasActiveFilters => selectedTypes.Count > 0 || favoritesOnly;

    public bool IsEmpty => Cards.Count == 0;

    public bool HasAlbumCards => Cards.Any(card =>
        string.Equals(card.Type, "pokemon", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(card.Type, "dragonball", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(card.Type, "minecraft", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(card.Type, "witcher3", StringComparison.OrdinalIgnoreCase));

    public CollectionViewModel(
        ICardStorageService cardStorageService,
        IAppNavigationService appNavigationService)
    {
        this.cardStorageService = cardStorageService;
        this.appNavigationService = appNavigationService;

        RefreshCommand = new AsyncRelayCommand(LoadAsync);

        _ = LoadAsync();
    }

    [RelayCommand]
    private Task NavigateToScannerAsync() =>
        appNavigationService.NavigateToScannerAsync();

    [RelayCommand]
    private Task SelectCardAsync(Card? card) =>
        card is null
            ? Task.CompletedTask
            : appNavigationService.NavigateToCardDetailAsync(card);

    [RelayCommand]
    private Task NavigateToAlbumsAsync() =>
        appNavigationService.NavigateToAlbumsAsync();

    [RelayCommand]
    private void ClearFilters()
    {
        selectedTypes.Clear();
        favoritesOnly = false;

        UpdateSelectedFilter();
        OnPropertyChanged(nameof(FavoritesOnly));
        ApplyFilters();
    }

    public void ApplyTypeFilters(
        IEnumerable<string> types,
        bool showFavoritesOnly = false)
    {
        selectedTypes.Clear();
        favoritesOnly = showFavoritesOnly;

        foreach (var type in types.Where(
                     x => !string.IsNullOrWhiteSpace(x)))
        {
            selectedTypes.Add(type);
        }

        // Evita conservar categorías que ya no existen.
        selectedTypes.RemoveWhere(type =>
            !AvailableTypes.Any(x =>
                string.Equals(
                    x.Type,
                    type,
                    StringComparison.OrdinalIgnoreCase)));

        UpdateSelectedFilter();
        OnPropertyChanged(nameof(FavoritesOnly));
        ApplyFilters();
    }

    private async Task LoadAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var cards = await cardStorageService.GetCardsAsync();

            Cards = new ObservableCollection<Card>(
                cards.OrderByDescending(card => card.CreatedAt));

            UpdateAvailableTypes();
            UpdateSelectedFilter();
            ApplyFilters();

            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasAlbumCards));
        }
        catch (Exception exception)
        {
            ErrorMessage = "No se pudo cargar la colección local.";
            System.Diagnostics.Debug.WriteLine(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateAvailableTypes()
    {
        var types = Cards
            .Select(card => card.Type)
            .Where(type => !string.IsNullOrWhiteSpace(type))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(type => type)
            .ToList();

        var filters = new List<CardTypeFilter>(types.Count);

        foreach (var type in types)
        {
            var filter = type.ToLowerInvariant() switch
            {
                "starwars" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Star Wars",
                    Icon = "filter_starwars.svg"
                },

                "minecraft" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Minecraft",
                    Icon = "filter_minecraft.svg"
                },

                "dragonball" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Dragon Ball",
                    Icon = "filter_dragonball.svg"
                },

                "pokemon" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Pokémon",
                    Icon = "filter_pokemon.svg"
                },

                "witcher3" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Witcher 3",
                    Icon = "filter_witcher3.svg"
                },

                "harrypotter" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Harry Potter",
                    Icon = "filter_harrypotter.svg"
                },

                "personal" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Personal",
                    Icon = "card_personalizada.svg"
                },

                "default" => new CardTypeFilter
                {
                    Type = type,
                    Label = "Predeterminadas",
                    Icon = "card_predefinida.svg"
                },

                _ => new CardTypeFilter
                {
                    Type = type,
                    Label = type,
                    Icon = "filter_default.svg"
                }
            };

            filters.Add(filter);
        }

        AvailableTypes = new ObservableCollection<CardTypeFilter>(filters);

        // Si una categoría desapareció de la colección,
        // deja de estar seleccionada.
        selectedTypes.RemoveWhere(type =>
            !AvailableTypes.Any(x =>
                string.Equals(
                    x.Type,
                    type,
                    StringComparison.OrdinalIgnoreCase)));
    }

    private void UpdateSelectedFilter()
    {
        foreach (var filter in AvailableTypes)
        {
            filter.IsSelected = selectedTypes.Contains(filter.Type);
        }

        OnPropertyChanged(nameof(SelectedTypes));
        OnPropertyChanged(nameof(SelectedTypeLabel));
        OnPropertyChanged(nameof(HasActiveFilters));
    }

    private void ApplyFilters()
    {
        var filtered = Cards.Where(card =>
            selectedTypes.Count == 0 ||
            selectedTypes.Contains(card.Type));

        if (favoritesOnly)
            filtered = filtered.Where(card => card.IsFavorite);

        FilteredCards = new ObservableCollection<Card>(
            filtered.OrderByDescending(card => card.CreatedAt));
    }
}
