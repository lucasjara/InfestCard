using InfestCard.Views;
using Microsoft.Extensions.DependencyInjection;

namespace InfestCard;

public partial class App : Application
{
    private readonly Page _startPage;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _startPage = services.GetRequiredService<CollectionPage>();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        NavigationPage.SetHasNavigationBar(_startPage, false);
        return new Window(new NavigationPage(_startPage));
    }
}