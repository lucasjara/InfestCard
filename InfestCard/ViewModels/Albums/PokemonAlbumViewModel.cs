using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Pokemon;

namespace InfestCard.ViewModels.Albums;

public partial class PokemonAlbumViewModel(
    IPokemonCatalogService pokemonCatalogService,
    ICardStorageService cardStorageService,
    IAppNavigationService appNavigationService) : BaseViewModel
{
    private const int MaximumSelectedGenerations = 3;
    private const int PageSize = 9;

    public ObservableCollection<PokemonAlbumPageData> PokemonPages { get; } = [];
    public ObservableCollection<PokemonGenerationFilter> AvailableGenerations { get; } = [];

    [ObservableProperty]
    private string? searchText = string.Empty;

    [ObservableProperty]
    private int currentPage;

    [ObservableProperty]
    private PokemonAlbumItem? selectedPokemonItem;

    private readonly List<PokemonAlbumItem> allPokemon = [];
    private CancellationTokenSource _searchDebounceCts = new();
    private int ownedPokemonCount;
    private int catalogCount;

    public string ProgressLabel =>
        $"{ownedPokemonCount} / {catalogCount} obtenidos";

    public int TotalPages => PokemonPages.Count;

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
    private async Task SelectPokemon(PokemonAlbumItem? item)
    {
        if (item is null)
            return;

        await appNavigationService.NavigateToPokemonDetailAsync(item.Id);
    }

    public string SelectedGenerationLabel
    {
        get
        {
            var selectedGens = AvailableGenerations.Where(g => g.IsSelected).Select(g => g.Generation).ToList();
            return selectedGens.Count switch
            {
                0 => "Primera generación",
                1 => selectedGens[0],
                _ => $"{selectedGens.Count} generaciones seleccionadas"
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
            var catalog = await pokemonCatalogService.GetCatalogAsync();
            var cards = await cardStorageService.GetCardsAsync();

            var ownedPokemon = cards
                .Where(card => string.Equals(
                    card.Type,
                    "pokemon",
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var ownedIds = ownedPokemon
                .Select(card => ParsePokedexId(card.Id))
                .Where(id => id > 0)
                .ToHashSet();

            var ownedNames = ownedPokemon
                .Select(card => NormalizeName(card.Name))
                .Where(name => name.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            allPokemon.Clear();
            foreach (var entry in catalog)
            {
                var normalizedName = NormalizeName(entry.Name);
                var isOwned = ownedIds.Contains(entry.Id) ||
                              ownedNames.Contains(normalizedName);

                allPokemon.Add(new PokemonAlbumItem
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    NormalizedName = normalizedName,
                    ImageUrl = entry.ImageUrl,
                    Generation = GetGeneration(entry.Id),
                    IsOwned = isOwned
                });
            }

            ownedPokemonCount = allPokemon.Count(pokemon => pokemon.IsOwned);
            catalogCount = catalog.Count;

            UpdateAvailableGenerations();
            ApplyFilters();
            CurrentPage = 0;
            OnPropertyChanged(nameof(ProgressLabel));
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "No se pudo cargar el álbum de Pokémon. Revisa tu conexión e inténtalo nuevamente.";
            OnPropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateAvailableGenerations()
    {
        var selectedGenerations = AvailableGenerations
            .Where(filter => filter.IsSelected)
            .Select(filter => filter.Generation)
            .ToHashSet(StringComparer.Ordinal);
        
        var generationGroups = allPokemon
            .Where(pokemon => !string.IsNullOrWhiteSpace(pokemon.Generation))
            .GroupBy(pokemon => pokemon.Generation)
            .OrderBy(generation => generation.Min(pokemon => pokemon.Id))
            .ToList();

        AvailableGenerations.Clear();

        foreach (var genGroup in generationGroups)
        {
            var gen = genGroup.Key;
            var totalCount = genGroup.Count();
            var ownedCount = genGroup.Count(p => p.IsOwned);

            AvailableGenerations.Add(new PokemonGenerationFilter
            {
                Generation = gen,
                TotalCount = totalCount,
                OwnedCount = ownedCount,
                IsSelected = selectedGenerations.Contains(gen)
            });
        }

        // Default to first generation if nothing selected
        if (!AvailableGenerations.Any(filter => filter.IsSelected) &&
            AvailableGenerations.Count > 0)
        {
            AvailableGenerations[0].IsSelected = true;
        }

        OnPropertyChanged(nameof(SelectedGenerationLabel));
    }

    public void ApplyGenerationFilters(IEnumerable<string> generations)
    {
        var availableGenerationNames = AvailableGenerations
            .Select(filter => filter.Generation)
            .ToHashSet(StringComparer.Ordinal);
        var generationsList = generations
            .Where(availableGenerationNames.Contains)
            .Distinct(StringComparer.Ordinal)
            .Take(MaximumSelectedGenerations)
            .ToList();

        if (generationsList.Count == 0 && AvailableGenerations.Count > 0)
            generationsList.Add(AvailableGenerations[0].Generation);

        foreach (var filter in AvailableGenerations)
        {
            filter.IsSelected = generationsList.Contains(filter.Generation);
        }

        OnPropertyChanged(nameof(SelectedGenerationLabel));
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var search = NormalizeName(SearchText ?? string.Empty);

        var selectedGenerations = AvailableGenerations
            .Where(g => g.IsSelected)
            .Select(g => g.Generation)
            .ToHashSet();

        var filteredPokemon = allPokemon.Where(item =>
            (search.Length == 0 || item.NormalizedName.Contains(search)) &&
            (selectedGenerations.Count == 0 || selectedGenerations.Contains(item.Generation)))
            .OrderBy(p => p.Id)
            .ToList();

        PokemonPages.Clear();

        SelectedPokemonItem = null;

        for (var i = 0; i < filteredPokemon.Count; i += PageSize)
        {
            var pageItems = new PokemonAlbumItem?[PageSize];
            for (var j = 0; j < PageSize && (i + j) < filteredPokemon.Count; j++)
                pageItems[j] = filteredPokemon[i + j];

            PokemonPages.Add(new PokemonAlbumPageData(pageItems));
        }

        if (CurrentPage >= PokemonPages.Count)
            CurrentPage = Math.Max(0, PokemonPages.Count - 1);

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

    private static int ParsePokedexId(string cardId)
    {
        if (string.IsNullOrWhiteSpace(cardId))
            return 0;

        var segments = cardId.Split(
            ['-', '_', '/', ':', ' '],
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var segment in segments)
        {
            if (int.TryParse(
                    segment,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var id) &&
                id is >= 1 and <= 1025)
            {
                return id;
            }
        }

        return 0;
    }

    private static string GetGeneration(int id) => id switch
    {
        <= 151 => "Generación I",
        <= 251 => "Generación II",
        <= 386 => "Generación III",
        <= 493 => "Generación IV",
        <= 649 => "Generación V",
        <= 721 => "Generación VI",
        <= 809 => "Generación VII",
        <= 905 => "Generación VIII",
        _ => "Generación IX"
    };
}

public sealed class PokemonAlbumItem
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string NormalizedName { get; init; } = string.Empty;

    public string DisplayName => IsOwned ? Name : "???";

    public string ImageUrl { get; init; } = string.Empty;

    public bool IsOwned { get; init; }

    public string Generation { get; init; } = string.Empty;

    public bool IsSelected { get; set; }
}

public sealed class PokemonAlbumPageData
{
    public PokemonAlbumItem?[] Items { get; } = new PokemonAlbumItem?[9];

    public PokemonAlbumPageData(PokemonAlbumItem?[] items)
    {
        for (var i = 0; i < items.Length && i < Items.Length; i++)
            Items[i] = items[i];
    }
}