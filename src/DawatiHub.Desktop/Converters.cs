using System.Globalization;
using System.Windows.Data;

namespace DawatiHub.Desktop;

public sealed class DateOnlyIsoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is DateOnly date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

public sealed class SerialConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is double serial ? Domain.ArabicText.FormatSerial(serial) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

public sealed class BytesConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not long bytes)
        {
            return string.Empty;
        }

        if (bytes >= 1024 * 1024)
        {
            return (bytes / 1024d / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        return (bytes / 1024d).ToString("0", CultureInfo.InvariantCulture) + " KB";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

public sealed class TimestampConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is DateTimeOffset stamp
            ? stamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// Chooses the presentation direction of a field or cell from its own content, so an Arabic
/// name is laid out right-to-left even when the surrounding interface is English, and a Latin
/// name stays left-to-right in the Arabic interface. The stored string is never reordered.
/// Neutral content (numbers, dates, punctuation, empty) inherits the container direction.
/// </summary>
public sealed class BidiDirectionConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Domain.ArabicText.DetectDirection(value as string) switch
        {
            Domain.TextDirection.RightToLeft => System.Windows.FlowDirection.RightToLeft,
            Domain.TextDirection.LeftToRight => System.Windows.FlowDirection.LeftToRight,
            _ => System.Windows.DependencyProperty.UnsetValue
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// Aligns a field to the side its own script starts from. Without this, an Arabic name in the
/// English grid and a Latin name in the Arabic grid both inherit the container's alignment and
/// look misplaced next to their neighbours.
/// </summary>
public sealed class BidiAlignmentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Domain.ArabicText.DetectDirection(value as string) switch
        {
            Domain.TextDirection.RightToLeft => System.Windows.TextAlignment.Right,
            Domain.TextDirection.LeftToRight => System.Windows.TextAlignment.Left,
            _ => System.Windows.DependencyProperty.UnsetValue
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}
