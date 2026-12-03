using Microsoft.Maui.Controls;

namespace InfestCard.Converters;

public class GenerationCountConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        if (value is InfestCard.Models.PokemonGenerationFilter filter)
        {
            return filter.TotalCount > 0 ? $"{filter.OwnedCount}/{filter.TotalCount}" : "";
        }
        return "";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}