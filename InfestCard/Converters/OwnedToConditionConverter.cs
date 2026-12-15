using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace InfestCard.Converters
{
    public class OwnedToConditionConverter : IValueConverter
    {
        public object? Convert(
            object? value,
            Type targetType,
            object? parameter,
            CultureInfo culture)
        {
            if (value is bool owned && owned)
                return "Obtenida";
            return "No obtenida";
        }

        public object? ConvertBack(
            object? value,
            Type targetType,
            object? parameter,
            CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
