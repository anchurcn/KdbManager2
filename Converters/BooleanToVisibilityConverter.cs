using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace KdbManager2.Converters;

/// <summary>
/// Converts boolean values to Visibility values
/// </summary>
public class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            // Check for invert parameter
            bool invert = parameter?.ToString()?.ToLowerInvariant() == "invert";
            
            if (invert)
                boolValue = !boolValue;
                
            return boolValue ? Visibility.Visible : Visibility.Collapsed;
        }
        
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Visibility visibility)
        {
            bool result = visibility == Visibility.Visible;
            
            // Check for invert parameter
            bool invert = parameter?.ToString()?.ToLowerInvariant() == "invert";
            
            if (invert)
                result = !result;
                
            return result;
        }
        
        return false;
    }
}
