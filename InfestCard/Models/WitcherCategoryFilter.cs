using CommunityToolkit.Mvvm.ComponentModel;

namespace InfestCard.Models;

public partial class WitcherCategoryFilter : ObservableObject
{
    public string Category { get; set; } = string.Empty;

    public int OwnedCount { get; set; }

    public int TotalCount { get; set; }

    public string DisplayLabel => TotalCount > 0 ? $"{Category} {OwnedCount}/{TotalCount}" : Category;

    [ObservableProperty]
    private bool isSelected;
}
