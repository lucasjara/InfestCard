#if ANDROID
using AndroidX.Lifecycle;
#endif

using InfestCard.Configuration;
using InfestCard.Data;
using InfestCard.Data.Repositories;
using InfestCard.Services.Implementations;
using InfestCard.Services.Implementations.Authentication;
using InfestCard.Services.Implementations.DragonBall;
using InfestCard.Services.Implementations.Minecraft;
using InfestCard.Services.Implementations.Pokemon;
using InfestCard.Services.Implementations.Witcher;
using InfestCard.Services.Interfaces;
using InfestCard.Services.Interfaces.Authentication;
using InfestCard.Services.Interfaces.DragonBall;
using InfestCard.Services.Interfaces.Minecraft;
using InfestCard.Services.Interfaces.Pokemon;
using InfestCard.Services.Interfaces.Witcher;
using InfestCard.ViewModels;
using InfestCard.ViewModels.Albums;
using InfestCard.ViewModels.Events;
using InfestCard.Views;
using InfestCard.Views.Albums;
using InfestCard.Views.Events;
using InfestCard.Views.Home;
using InfestCard.Views.Authentication;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography.X509Certificates;
using ZXing.Net.Maui.Controls;

namespace InfestCard
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Main
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<MainPage>();

            // Database
            builder.Services.AddSingleton<AppDatabase>();
            builder.Services.AddSingleton<ICardRepository, CardRepository>();
            builder.Services.AddSingleton<ICardStorageService, CardStorageService>();

            // API
            var apiOptions = new ApiOptions
            {
                BaseUrl = string.Empty,
                CertificatePins = new Dictionary<string, string>
                {
                    // Example: { "api.infestcard.com", "sha256/AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=" }
                }
            };
            builder.Services.AddSingleton(apiOptions);

            builder.Services.AddSingleton(sp =>
            {
                var options = sp.GetRequiredService<ApiOptions>();
                var handler = new HttpClientHandler
                {
                    AllowAutoRedirect = false,
                    MaxConnectionsPerServer = 10
                };

                if (options.CertificatePins.Count > 0)
                {
                    handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
                    {
                        if (cert == null || message.RequestUri == null)
                        {
                            return errors == System.Net.Security.SslPolicyErrors.None;
                        }

                        var host = message.RequestUri.Host;
                        if (options.CertificatePins.TryGetValue(host, out var expectedPin))
                        {
                            var actualPin = GetPublicKeyPin(cert);
                            return string.Equals(actualPin, expectedPin, StringComparison.OrdinalIgnoreCase);
                        }

                        return errors == System.Net.Security.SslPolicyErrors.None;
                    };
                }

                var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(10),
                    MaxResponseContentBufferSize = 5 * 1024 * 1024
                };

                return client;
            });
            builder.Services.AddSingleton<ICardApiService, CardApiService>();
            builder.Services.AddSingleton<IPokemonCatalogService, PokemonCatalogService>();
            builder.Services.AddSingleton<IDragonBallCatalogService, DragonBallCatalogService>();
            builder.Services.AddSingleton<IMinecraftCatalogService, MinecraftCatalogService>();
            builder.Services.AddSingleton<IWitcherCatalogService, WitcherCatalogService>();
            builder.Services.AddSingleton<IPokemonDetailService, PokemonDetailService>();

            // Images
            builder.Services.AddSingleton<ICardImageService, CardImageService>();

            // Camera and QR
            builder.Services.AddSingleton<ICameraPermissionService, CameraPermissionService>();
            builder.Services.AddTransient<IQrScannerService, QrScannerService>();

            // Navigation
            builder.Services.AddSingleton<IAppNavigationService, AppNavigationService>();

            // Event guide
            builder.Services.AddSingleton<
                IGuideNavigationService,
                GuideNavigationService>();

            builder.Services.AddTransient<ExplorerMapViewModel>();
            builder.Services.AddTransient<ExplorerMapPage>();

            // Stands
            builder.Services.AddTransient<StandsViewModel>();
            builder.Services.AddTransient<StandsPage>();

            // Activities
            builder.Services.AddTransient<ActivitiesViewModel>();
            builder.Services.AddTransient<ActivitiesPage>();

            // Workshops
            builder.Services.AddTransient<WorkshopsViewModel>();
            builder.Services.AddTransient<WorkshopsPage>();

            // Tournaments
            builder.Services.AddTransient<TournamentsViewModel>();
            builder.Services.AddTransient<TournamentsPage>();

            // Cosplay
            builder.Services.AddTransient<CosplayViewModel>();
            builder.Services.AddTransient<CosplayPage>();

            // Experiences
            builder.Services.AddTransient<ExperiencesViewModel>();
            builder.Services.AddTransient<ExperiencesPage>();

            // Sponsors
            builder.Services.AddTransient<SponsorsViewModel>();
            builder.Services.AddTransient<SponsorsPage>();
            
            // Services
            builder.Services.AddTransient<ServicesViewModel>();
            builder.Services.AddTransient<ServicesPage>();

            // Information
            builder.Services.AddTransient<InformationViewModel>();
            builder.Services.AddTransient<InformationPage>();

            // Collection
            builder.Services.AddSingleton<CollectionViewModel>();
            builder.Services.AddSingleton<CollectionPage>();

            // Albums
            builder.Services.AddTransient<AlbumsViewModel>();
            builder.Services.AddTransient<AlbumsPage>();
            builder.Services.AddTransient<PokemonAlbumViewModel>();
            builder.Services.AddTransient<PokemonAlbumPage>();
            builder.Services.AddTransient<DragonBallAlbumViewModel>();
            builder.Services.AddTransient<DragonBallAlbumPage>();
            builder.Services.AddTransient<MinecraftAlbumViewModel>();
            builder.Services.AddTransient<MinecraftAlbumPage>();
            builder.Services.AddTransient<WitcherAlbumViewModel>();
            builder.Services.AddTransient<WitcherAlbumPage>();

            // Pokemon detail
            builder.Services.AddTransient<PokemonDetailViewModel>();
            builder.Services.AddTransient<PokemonDetailPage>();

            // Card detail
            builder.Services.AddTransient<CardDetailViewModel>();
            builder.Services.AddTransient<CardDetailPage>();

            // Scanner
            builder.Services.AddTransient<ScannerViewModel>();
            builder.Services.AddTransient<ScannerPage>();

            // QR Code
            builder.Services.AddTransient<QrCodePage>();

            // Sharing
            builder.Services.AddSingleton<ICardShareService, CardShareService>();
            // Home Page
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddSingleton<HomePage>();
            // Authentication
            builder.Services.AddSingleton<IAuthService, AuthService>();
            //builder.Services.AddTransient<WelcomeViewModel>();
            builder.Services.AddTransient<WelcomePage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static string GetPublicKeyPin(X509Certificate2 cert)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var publicKey = cert.GetPublicKey();
            var hash = sha256.ComputeHash(publicKey);
            return $"sha256/{Convert.ToBase64String(hash)}";
        }
    }
}