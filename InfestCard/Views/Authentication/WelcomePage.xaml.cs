using InfestCard.Services.Interfaces.Authentication;
using InfestCard.Views;

namespace InfestCard.Views.Authentication;

public partial class WelcomePage : ContentPage
{
    private readonly CollectionPage _collectionPage;
    private readonly IAuthService _authService;

    public WelcomePage(CollectionPage collectionPage, IAuthService authService)
    {
        InitializeComponent();

        _collectionPage = collectionPage;
        _authService = authService;
    }

    private async void OnGuestClicked(
        object sender,
        EventArgs e)
    {
        GuestButton.IsEnabled = false;

        try
        {
            // Save the guest choice so next time we skip WelcomePage
            Preferences.Set("is_guest", true);

            NavigationPage.SetHasNavigationBar(
                _collectionPage,
                false
            );

            await Navigation.PushAsync(_collectionPage);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No fue posible abrir la colección: {ex.Message}",
                "Aceptar"
            );
        }
        finally
        {
            GuestButton.IsEnabled = true;
        }
    }

    private async void OnGoogleLoginClicked(
        object sender,
        EventArgs e)
    {
        var button = (Border?)sender;
        if (button != null)
        {
            button.IsEnabled = false;
        }

        try
        {
            var (success, userId, error) = await _authService.LoginWithGoogleAsync();

            if (success)
            {
                await DisplayAlertAsync(
                    "Éxito",
                    $"Has iniciado sesión como: {userId}",
                    "Aceptar"
                );

                NavigationPage.SetHasNavigationBar(
                    _collectionPage,
                    false
                );

                await Navigation.PushAsync(_collectionPage);
            }
            else
            {
                await DisplayAlertAsync(
                    "Error de autenticación",
                    error ?? "No se pudo iniciar sesión con Google",
                    "Aceptar"
                );
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"Ocurrió un error inesperado: {ex.Message}",
                "Aceptar"
            );
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
            }
        }
    }
}