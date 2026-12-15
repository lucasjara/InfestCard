using CommunityToolkit.Mvvm.ComponentModel;

namespace InfestCard.Models;

public partial class DragonBallRaceFilter : ObservableObject
{
    public string Race { get; set; } = string.Empty;

    public int OwnedCount { get; set; }

    public int TotalCount { get; set; }

    public string DisplayLabel => TotalCount > 0 ? $"{Race} {OwnedCount}/{TotalCount}" : Race;

    [ObservableProperty]
    private bool isSelected;
}
