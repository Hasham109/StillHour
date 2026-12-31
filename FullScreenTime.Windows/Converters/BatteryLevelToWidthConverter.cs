using System.Globalization;
using System.Windows.Data;

namespace FullScreenTime.Windows.Converters;

/// <summary>
/// Converts a battery fill ratio (0.0..1.0) into an inner track width in DIPs.
/// </summary>
public sealed class BatteryLevelToWidthConverter : IValueConverter
{
    public double MaxWidth { get; set; } = 25.0;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double ratio = value switch
        {
            double d => d,
            float f => f,
            int i => i / 100.0,
            _ => 0.0
        };

        double max = MaxWidth;
        if (parameter is double pDouble && pDouble > 0)
        {
            max = pDouble;
        }
        else if (parameter is string pStr && double.TryParse(pStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && parsed > 0)
        {
            max = parsed;
        }

        ratio = Math.Clamp(ratio, 0.0, 1.0);
        if (ratio <= 0.0)
        {
            return 0.0;
        }

        // Preserve a minimal visible sliver for 1%..4% while scaling proportionally across 0..100%.
        double width = ratio * max;
        return Math.Max(1.5, Math.Min(max, width));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
