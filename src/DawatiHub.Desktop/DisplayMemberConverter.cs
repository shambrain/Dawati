using System.Globalization;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Data;

namespace DawatiHub.Desktop;

/// <summary>
/// Resolves the text a ComboBox should show in its closed selection box. The custom ComboBox
/// template cannot use the built-in DisplayMemberPath presenter, so this converter applies the
/// path itself, including nested paths such as <c>Family.Code</c>, and unwraps ComboBoxItem
/// content for the document-type picker.
/// </summary>
public sealed class DisplayMemberConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is null)
        {
            return string.Empty;
        }

        var item = values[0];
        if (item is ComboBoxItem comboBoxItem)
        {
            return comboBoxItem.Content?.ToString() ?? string.Empty;
        }

        var path = values.Length > 1 ? values[1] as string : null;
        if (string.IsNullOrWhiteSpace(path))
        {
            return item.ToString() ?? string.Empty;
        }

        object? current = item;
        foreach (var part in path.Split('.'))
        {
            if (current is null)
            {
                return string.Empty;
            }

            var property = current.GetType().GetProperty(
                part,
                BindingFlags.Public | BindingFlags.Instance);

            current = property?.GetValue(current);
        }

        return current?.ToString() ?? string.Empty;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
