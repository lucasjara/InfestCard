using Microsoft.Maui.Controls;

namespace InfestCard.Converters;

public class GenerationCountConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        if (value is InfestCard.Models.PokemonGenerationFilter pokemonFilter)
        {
            return pokemonFilter.TotalCount > 0 ? $"{pokemonFilter.OwnedCount}/{pokemonFilter.TotalCount}" : "";
        }

        if (value is InfestCard.Models.DragonBallRaceFilter dragonBallFilter)
        {
            return dragonBallFilter.TotalCount > 0 ? $"{dragonBallFilter.OwnedCount}/{dragonBallFilter.TotalCount}" : "";
        }

        if (value is InfestCard.Models.MinecraftMobFilter minecraftFilter)
        {
            return minecraftFilter.TotalCount > 0 ? $"{minecraftFilter.OwnedCount}/{minecraftFilter.TotalCount}" : "";
        }

        if (value is InfestCard.Models.WitcherCategoryFilter witcherFilter)
        {
            return witcherFilter.TotalCount > 0 ? $"{witcherFilter.OwnedCount}/{witcherFilter.TotalCount}" : "";
        }

        return "";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}