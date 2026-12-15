using System.Windows.Input;
using InfestCard.Models;

namespace InfestCard.Views.Components;

public partial class AlbumCardView : ContentView
{
    public static readonly BindableProperty ItemProperty = BindableProperty.Create(
        nameof(Item),
        typeof(IAlbumCardItem),
        typeof(AlbumCardView));

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command),
        typeof(ICommand),
        typeof(AlbumCardView));

    public AlbumCardView()
    {
        InitializeComponent();
    }

    public IAlbumCardItem? Item
    {
        get => (IAlbumCardItem?)GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }
}
