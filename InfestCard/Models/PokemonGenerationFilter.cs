using CommunityToolkit.Mvvm.ComponentModel;

namespace InfestCard.Models;

public partial class PokemonGenerationFilter : ObservableObject
{
    public string Generation { get; set; } = string.Empty;
    public int OwnedCount { get; set; }
    public int TotalCount { get; set; }

    public string DisplayLabel => TotalCount > 0 ? $"{Generation} {OwnedCount}/{TotalCount}" : Generation;

    [ObservableProperty]
    private bool isSelected;
}