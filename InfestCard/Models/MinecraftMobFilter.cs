using CommunityToolkit.Mvvm.ComponentModel;

namespace InfestCard.Models;

public partial class MinecraftMobFilter : ObservableObject
{
    public string MobType { get; set; } = string.Empty;

    public int OwnedCount { get; set; }

    public int TotalCount { get; set; }

    public string DisplayLabel => TotalCount > 0 ? $"{MobType} {OwnedCount}/{TotalCount}" : MobType;

    [ObservableProperty]
    private bool isSelected;
}
