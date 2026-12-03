using CommunityToolkit.Mvvm.Input;
using InfestCard.Services.Interfaces;
using InfestCard.ViewModels;

namespace InfestCard.ViewModels.Albums;

public partial class AlbumsViewModel(IAppNavigationService appNavigationService)
    : BaseViewModel
{
    [RelayCommand]
    private Task OpenPokemonAlbumAsync() =>
        appNavigationService.NavigateToPokemonAlbumAsync();
}
