using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace cutV.Converters
{
    /// <summary>
    /// Converter chuyển đổi count thành Visibility
    /// </summary>
    public class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                bool isInverse = parameter?.ToString() == "Inverse";
                bool hasItems = count > 0;
                
                if (isInverse)
                    hasItems = !hasItems;
                
                return hasItems ? Visibility.Visible : Visibility.Collapsed;
            }
            
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
