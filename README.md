# InfestCard

InfestCard is a mobile application that allows users to scan and process QR codes associated with INFEST, manage their personal card collections, explore collectible cards from popular franchises, and share their cards with other users. The application includes a card collection system, QR code scanning, category filtering, and an interactive card showcase experience.

## Features

### Authentication
- Google Sign-In via Google Identity Services (Android)
- Guest mode with persistent preference (skip welcome screen on next launch)
- Windows Credential Manager integration via Web Authentication Broker

### Card Albums
- **Pokémon Album**: Full Pokédex (1025 species) with 3×3 grid pagination, search (debounced), generation filters (I–IX), ownership detection via SQLite, and tap-to-view detail
- **Dragon Ball Album**: Character catalog with race filters, pagination, search, and ownership tracking
- **Minecraft Album**: Mob catalog with type filters, pagination, search, and ownership tracking
- **Pokémon Detail Page**: Height, weight, types, base stats with visual bars, abilities (including hidden), error handling with retry
- **Album Navigation**: Dedicated albums page to select between Pokémon, Dragon Ball, and Minecraft albums

### Card Collection
- Browse your card collection in a responsive grid layout
- Filter cards by type/category (Star Wars, Minecraft, Dragon Ball, Pokémon, Witcher 3, Harry Potter, and more)
- View detailed card information with holographic 3D showcase view
- Share cards as images
- Generate QR codes for individual cards
- Delete cards from collection

### Card Types & Categories
Each card type has its own set of categories with distinct colors:

- **Magic**: Magia, Fuego, Agua, Naturaleza, Oscuridad
- **Pokémon**: Normal, Fuego, Agua, Eléctrico, Planta, Hielo, Lucha, Veneno, Tierra, Volador, Psíquico, Bicho, Roca, Fantasma, Dragón, Acero, Hada
- **Star Wars**: Jedi, Sith, Cazarecompensas, Imperial, Rebelde, Droide
- **Dragon Ball**: Saiyan, Namekiano, Humano, Majin, Raza de Freezer, Androide, Dios, Ángel, Maligno, Nucléico, Otro
- **Minecraft**: Pasivo, Neutral, Hostil, Jefe
- **Witcher 3**: Brujo, Principal, Secundario, Hechicera, Monstruo, Antagonista, Noble, Soldado, Mercader
- **Harry Potter**: Gryffindor, Slytherin, Ravenclaw, Hufflepuff

### Event Guide
- Browse event information, activities, workshops, tournaments, stands, sponsors, services, and cosplay
- Interactive explorer map
- Experience and information sections

### Scanner
- QR code scanner for importing cards
- Select images from gallery

### Additional Features
- Barcode/QR reader (ZXing.Net.Maui)
- SQLite local database for card storage
- Card sharing via native share sheet
- Collection filtering with multiple category selection

## Tech Stack

- **Framework**: .NET MAUI (net10.0)
- **Target Platforms**: Android, iOS, macOS (MacCatalyst), Windows
- **MVVM**: CommunityToolkit.Mvvm
- **Database**: sqlite-net-pcl + SQLitePCLRaw
- **QR/Barcode**: ZXing.Net.Maui.Controls
- **Logging**: Microsoft.Extensions.Logging.Debug
- **External APIs**: PokeAPI (Pokémon), Dragon Ball API, Minecraft API
- **Image Caching**: Local file cache with SHA-256 hashing

## Project Structure

```
InfestCard/
├── Configuration/          # App configuration (ApiOptions)
├── Converters/             # XAML value converters
├── Data/                   # Database, entities, repositories
├── Models/                 # Domain models
├── Platforms/              # Platform-specific code (Android, iOS, MacCatalyst, Windows)
├── Resources/              # Images, fonts, styles, raw assets
├── Services/
│   ├── Implementations/    # Service implementations
│   └── Interfaces/         # Service contracts
├── ViewModels/             # MVVM view models
└── Views/                  # XAML pages
    ├── Albums/             # Pokémon, Dragon Ball, Minecraft album pages + detail
    ├── Authentication/     # Welcome/login page
    ├── Cards/              # Collection, detail, showcase, scanner, QR
    ├── Components/         # Reusable components
    ├── Events/             # Event guide pages
    └── Home/               # Home page
```

## Getting Started

### Prerequisites
- .NET 10 SDK
- Visual Studio 2022 with .NET MAUI workload
- Android SDK (for Android builds)

### Build & Run

```bash
# Debug build (all platforms)
dotnet build

# Android release (AAB)
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=aab
```

### Google Sign-In Setup
1. Create a project in [Google Cloud Console](https://console.cloud.google.com/)
2. Enable Google+ API
3. Create OAuth 2.0 credentials (Desktop app type)
4. Add redirect URI: `http://localhost/auth/google/callback`
5. Replace `GoogleClientId` in `Services/Implementations/Authentication/AuthService.cs`

## License

See [LICENSE.txt](LICENSE.txt) for details.