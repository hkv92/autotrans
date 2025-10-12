using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace cutV
{
    /// <summary>
    /// Converter để chuyển đổi Boolean thành Visibility với khả năng inverse
    /// </summary>
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool boolValue = value is bool && (bool)value;
            bool inverse = parameter?.ToString() == "Inverse";
            
            if (inverse)
                boolValue = !boolValue;
                
            return boolValue ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool visible = value is Visibility && (Visibility)value == Visibility.Visible;
            bool inverse = parameter?.ToString() == "Inverse";
            
            if (inverse)
                visible = !visible;
                
            return visible;
        }
    }
}
