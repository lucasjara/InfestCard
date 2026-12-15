using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace InfestCard.Models;

public interface IAlbumCardItem : INotifyPropertyChanged
{
    string Name { get; }

    string DisplayName { get; }

    string ImageUrl { get; }

    string? DisplayImageUrl { get; }

    bool IsOwned { get; }

    bool IsSelected { get; set; }
}

public abstract class AlbumItemBase : IAlbumCardItem
{
    private bool isSelected;
    private string? localImagePath;

    public event PropertyChangedEventHandler? PropertyChanged;

    public virtual string Name { get; init; } = string.Empty;

    public string NormalizedName { get; init; } = string.Empty;

    public string DisplayName => IsOwned ? Name : "???";

    public string ImageUrl { get; init; } = string.Empty;

    public virtual bool IsOwned { get; init; }

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value)
                return;

            isSelected = value;
            OnPropertyChanged();
        }
    }

    public string? LocalImagePath => localImagePath;

    public string? DisplayImageUrl =>
        !string.IsNullOrWhiteSpace(localImagePath)
            ? localImagePath
            : string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl;

    public void SetLocalImagePath(string? path)
    {
        if (string.Equals(localImagePath, path, StringComparison.Ordinal))
            return;

        localImagePath = path;
        OnPropertyChanged(nameof(LocalImagePath));
        OnPropertyChanged(nameof(DisplayImageUrl));
    }

    protected virtual void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
