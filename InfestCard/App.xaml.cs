using InfestCard.Views;
using InfestCard.Views.Authentication;
using InfestCard.Views.Home;
using Microsoft.Extensions.DependencyInjection;

namespace InfestCard;

public partial class App : Application
{
    private readonly CollectionPage _collectionPage;
    private readonly Page _startPage;

    public App(IServiceProvider services)
    {
        InitializeComponent();

        // Check if user previously chose guest mode
        var isGuest = Preferences.Get("is_guest", false);

        if (isGuest)
        {
            _collectionPage = services.GetRequiredService<CollectionPage>();
            _startPage = _collectionPage;
        }
        else
        {
            _startPage = services.GetRequiredService<WelcomePage>();
        }
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        NavigationPage.SetHasNavigationBar(_startPage, false);
        return new Window(new NavigationPage(_startPage));
    }
}