using InfestCard.ViewModels.Albums;

namespace InfestCard.Views.Albums;

public partial class AlbumsPage : ContentPage
{
    public AlbumsPage(AlbumsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
