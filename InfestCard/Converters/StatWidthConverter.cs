using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace InfestCard.ViewModels.Albums;

public sealed class StatWidthConverter : IValueConverter, IMarkupExtension<StatWidthConverter>
{
    public static StatWidthConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int baseStat)
            return 0;

        var maxWidth = parameter is string s && int.TryParse(s, out var parsed) ? parsed : 200.0;
        var width = (double)baseStat / 255.0 * maxWidth;
        return Math.Max(0, Math.Min(width, maxWidth));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();

    public StatWidthConverter ProvideValue(IServiceProvider serviceProvider) => Instance;

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => Instance;
}
