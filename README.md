# InfestCard

InfestCard is a cross-platform mobile application built with .NET MAUI and C#. Android is the primary platform (`net10.0-android`), with iOS, MacCatalyst, and Windows targets configured conditionally. The app lets users discover, scan/import, collect, view, and share digital INFEST cards, combining Google sign-in and guest access, franchise albums, an event guide, QR scanning and generation, a REST-based card import flow, and local SQLite persistence.

## Features

### Authentication
- Google Sign-In on Android using Google Play Services Auth (`Xamarin.GooglePlayServices.Auth`), with the sign-in result handled by `MainActivity`
- Guest access from the welcome page; the guest choice is saved in MAUI `Preferences` under `is_guest`
- Authentication is Android-only in the current implementation: other platforms return an error indicating Google Sign-In is only available on Android
- The welcome page (`WelcomePage`) exists and is registered in DI, although the current app startup opens `CollectionPage` directly

### Card Albums
- **Pokémon Album**: National Pokédex catalog (1025 species, loaded from PokeAPI and cached locally), 3×3 grid pagination, debounced search, generation filters (I–IX, up to 3 selected), ownership detection via locally stored cards (by ID or name), and tap-to-view detail for owned Pokémon
- **Dragon Ball Album**: Character catalog from the Dragon Ball API with race filters (up to 3), pagination, debounced search, ownership tracking, and progress indicator
- **Minecraft Album**: Mob catalog from MC-Craft API with mob type filters, pagination, debounced search, ownership tracking, and progress indicator
- **The Witcher Album**: Character catalog from the INFEST Witcher API with category filters (Brujo, Principal, Secundario, Hechicera, Monstruo, Antagonista, Noble, Soldado, Mercader; up to 3 selected), pagination, debounced search, and ownership tracking
- Filter pages for each album, accessible from the album screens
- **Pokémon Detail Page**: Official artwork, height, weight, types, base stats with visual bars, abilities (including hidden), and error handling with retry
- **Album Navigation**: Dedicated albums page to choose between Pokémon, Dragon Ball, Minecraft, and The Witcher albums
- Album catalogs and Pokémon details are cached on disk (24-hour TTL for catalogs, 7-day TTL for details); album images are cached using SHA-256-derived local filenames

### Card Collection
- Browse the local collection in a responsive grid layout, including a dedicated filters dialog
- Filter cards by type/category (Pokémon, Dragon Ball, Minecraft, Witcher 3, Star Wars, Harry Potter, Personal, Predeterminadas, and any other stored type), combined with a favorites-only filter
- View detailed card information with a holographic 3D showcase view (tilt/drag interaction with animated shine effects)
- Share a card as a rendered image via the native share sheet
- Generate a QR code containing the card payload for sharing/importing
- Delete cards from the collection (with confirmation)
- Mark/unmark favorites and filter the collection to show favorites only

### Card Types & Categories
Each card type has its own set of categories with distinct colors/labels:

- **Magic**: Magia, Fuego, Agua, Naturaleza, Oscuridad
- **Pokémon**: Normal, Fuego, Agua, Eléctrico, Planta, Hielo, Lucha, Veneno, Tierra, Volador, Psíquico, Bicho, Roca, Fantasma, Dragón, Acero, Hada
- **Star Wars**: Jedi, Sith, Cazarecompensas, Imperial, Rebelde, Droide
- **Dragon Ball**: Saiyan, Namekiano, Humano, Majin, Raza de Freezer, Androide, Dios, Ángel, Maligno, Nucléico, Otro
- **Minecraft**: Pasivo, Neutral, Hostil, Jefe
- **Witcher 3**: Brujo, Principal, Secundario, Hechicera, Monstruo, Antagonista, Noble, Soldado, Mercader
- **Harry Potter**: Gryffindor, Slytherin, Ravenclaw, Hufflepuff

### Event Guide
- Event guide accessible from `ExplorerMapPage`, a menu-style navigator to event modules
- Modules: Stands, Activities, Workshops, Tournaments, Cosplay, Experiences, Sponsors, Services, and Information
- Search and category filtering across list modules (stands, activities, workshops, tournaments, cosplay, experiences, sponsors, services)
- Information module with event details (dates, venue, description, cover image)
- Event module content is currently seeded locally in the app rather than fetched from a remote API

### Scanner
- Camera QR code scanning with ZXing.Net.Maui (`CameraBarcodeReaderView`), including zoom control, animated scan frame/line, and duplicate-scan suppression
- Card import from a QR payload: the QR contains JSON with card data and quantity, which is validated, mapped, image-prepared, and saved locally via SQLite
- Image selection from the device gallery via `MediaPicker` and QR decoding from the selected image
- Camera runtime permission requested when the scanner appears; gallery access uses the system photo picker (no external storage permission requested)

### Additional Features
- Local image cache in the app's private data directory with SHA-256-derived filenames, size limits, blocked private/local hosts, and image type/header validation; falls back to the bundled `card_placeholder.svg`
- SQLite local database (`infestcard.db3`) with write-ahead logging (WAL), indexes on card type and creation date, automatic migration for the `IsFavorite` column, and upsert-by-card-ID storage
- Card sharing via native share sheet
- QR payload generation for individual cards (JSON serialization of card fields and quantity)
- Safe handling of invalid QR payloads, network failures, image download errors, and database errors

## Tech Stack

- **Framework**: .NET MAUI (`net10.0`), `Microsoft.Maui.Controls` 10.0.120
- **Target Platforms**: Android (primary, API 23+); iOS 15.0+, MacCatalyst 17.0+, and Windows 10.0.17763+ configured conditionally in the `.csproj`
- **MVVM**: CommunityToolkit.Mvvm 8.4.2
- **Database**: sqlite-net-pcl 1.11.285 + SQLitePCLRaw.bundle_green 2.1.11
- **QR/Barcode**: ZXing.Net.Maui.Controls 0.10.4
- **Authentication**: Google Play Services Auth (`Xamarin.GooglePlayServices.Auth` 119.0.0) on Android, plus AndroidX support packages
- **Logging**: Microsoft.Extensions.Logging.Debug 10.0.14 (Debug builds)
- **External APIs**:
  - PokeAPI (`https://pokeapi.co/api/v2/...`) for Pokémon catalog and detail
  - Dragon Ball API (`https://dragonball-api.com/api/characters`) for Dragon Ball catalog
  - MC-Craft API (`https://api.mc-craft.com/mobs/en`) for Minecraft mobs
  - INFEST Witcher API (`https://infest.cl/api/witcher3`) for Witcher characters
- **Image Caching**: Local file cache with SHA-256-derived filenames and disk caching for catalog/detail JSON

## Project Structure

```
InfestCard/
├── Configuration/          # ApiOptions (BaseUrl, CertificatePins)
├── Converters/             # XAML value converters
├── Data/                   # AppDatabase, entities, card repository
├── Models/                 # Domain models (Card, API response, album entries, events)
│   └── Events/             # Activity, Cosplay, Experience, Information, Service, Sponsor, Stand, Tournament, Workshop items
├── Platforms/              # Platform-specific code (Android, iOS, MacCatalyst, Windows)
├── Resources/              # Images, fonts, styles, raw assets, icon, splash
├── Services/
│   ├── Implementations/    # Service implementations (Auth, Pokemon, DragonBall, Minecraft, Witcher, navigation, camera, card API/image/share/storage)
│   └── Interfaces/         # Service contracts
├── ViewModels/
│   ├── Albums/             # Album view models, image loader, helpers
│   ├── Cards/              # Collection, detail, scanner view models
│   └── Events/             # Event guide view models
├── Views/
│   ├── Albums/             # Pokémon, Dragon Ball, Minecraft, Witcher album pages + filters + Pokémon detail
│   ├── Authentication/     # Welcome/login page
│   ├── Cards/              # Collection, detail, showcase, scanner, QR, filters pages
│   ├── Components/         # Reusable components (AlbumCardView, EmptyCollectionView)
│   ├── Events/             # Event guide pages
│   └── HomePage.xaml       # Home page (under Views/Home namespace)
├── App.xaml / App.xaml.cs
├── AppShell.xaml / AppShell.xaml.cs
├── MainPage.xaml / MainPage.xaml.cs
├── MauiProgram.cs          # DI registration and app bootstrap
└── InfestCard.csproj
InfestCard.Tests/
└── InfestCard.Tests/       # xUnit test project (links source files from the app)
InfestCard.slnx             # Solution file (references InfestCard.csproj)
docs/
└── PROJECT_BRIEF.md        # Original Spanish project brief
```

## Getting Started

### Prerequisites
- .NET 10 SDK
- .NET MAUI workload and Android workload/SDK for Android builds (e.g., `dotnet workload install maui-android` or the MAUI workload for your platform)
- Visual Studio 2022 with .NET MAUI workload, or the .NET CLI
- Android SDK / emulator or device for running the Android target

### Build & Run

```bash
# Restore and build the app (all configured targets)
dotnet build

# Build for Android specifically
dotnet build -f net10.0-android

# Run on a connected Android device/emulator
dotnet build -t:Run -f net10.0-android

# Android release (AAB)
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=aab
```

### Google Sign-In Setup
The Android implementation uses a hardcoded OAuth client ID constant (`GoogleClientId`) in `Services/Implementations/Authentication/AuthService.cs`, used as the server/client ID for `RequestIdToken`. To configure Google Sign-In:

1. Create/configure a project in [Google Cloud Console](https://console.cloud.google.com/) and enable the Google Sign-In / Google Identity services you need.
2. Create an OAuth 2.0 client ID (Android app type) matching the application ID `cl.infest.infestcard` and the signing certificate SHA-1, and configure the web/server client ID used for ID tokens as needed.
3. Replace the `GoogleClientId` constant in `Services/Implementations/Authentication/AuthService.cs` with your own client ID (do not commit real secrets or private values).
4. On non-Android platforms, Google Sign-In currently returns an unavailable error and only guest access is available.

### API & Network Configuration
- `Configuration/ApiOptions.cs` defines `BaseUrl` (used to resolve relative `imageUrl` values) and `CertificatePins` (host-to-SHA-256 public-key pin map).
- In `MauiProgram.cs`, `ApiOptions` is currently initialized with an empty `BaseUrl` and empty `CertificatePins`; the `HttpClient` is configured with a 10-second timeout, 5 MB response buffer limit, auto-redirect disabled, and pin validation callback support when pins are provided.
- Relative image URLs are resolved against `BaseUrl` only when it is an absolute URL; otherwise they are left unchanged and card images fall back to the placeholder.
- Card import from QR codes parses the QR JSON directly on-device (no remote card API call is made in the current implementation).

## Testing

Tests live in `InfestCard.Tests/InfestCard.Tests` (xUnit, targeting `net10.0`) and compile the relevant app source files as linked files. Run them with:

```bash
dotnet test InfestCard.Tests/InfestCard.Tests/InfestCard.Tests.csproj
```

Note: `InfestCard.slnx` currently references only `InfestCard/InfestCard.csproj`, so use the test project path above (or add the test project to the solution) to run the suite.

Coverage includes:
- `AlbumImageLoaderTests`: image download deduplication and local path assignment
- `AlbumViewModelHelpersTests`: search text normalization, fixed-size pagination, exclusive multi-select filter helpers
- `BaseListViewModelTests`: event module category/search filtering and ordering
- `CollectionViewModelFavoritesTests`: favorites-only and combined category/favorites filtering
- `PokemonAlbumViewModelTests`: ownership matching by ID prefix/name, search filtering, generation filters, pagination
- `PokemonDetailViewModelTests`: detail loading, formatting, and error/retry behavior
- `QrScannerServiceTests`: duplicate QR code suppression and reset
- `WitcherAlbumViewModelTests`: category filter behavior (including "all categories" and selection limits)

## License

See [LICENSE.txt](LICENSE.txt) for details.
