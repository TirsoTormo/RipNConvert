using System.Globalization;
using System.Windows.Data;

namespace RipNConvert.Converters;

public class InverseBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => !(value is true);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => !(value is true);
}
