using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace AutoTrans.Presentation.Converters
{
    /// <summary>
    /// Converter chuyển đổi Boolean thành Visibility
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                // Kiểm tra parameter để xem có invert không
                bool invert = parameter?.ToString()?.ToLower() == "invert";
                
                if (invert)
                {
                    return boolValue ? Visibility.Collapsed : Visibility.Visible;
                }
                
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }

            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                bool invert = parameter?.ToString()?.ToLower() == "invert";
                
                if (invert)
                {
                    return visibility != Visibility.Visible;
                }
                
                return visibility == Visibility.Visible;
            }

            return false;
        }
    }

    /// <summary>
    /// Converter chuyển đổi string thành Visibility (Empty = Collapsed)
    /// </summary>
    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? stringValue = value?.ToString();
            bool isEmpty = string.IsNullOrWhiteSpace(stringValue);
            
            // Kiểm tra parameter để xem có invert không
            bool invert = parameter?.ToString()?.ToLower() == "invert";
            
            if (invert)
            {
                return isEmpty ? Visibility.Visible : Visibility.Collapsed;
            }
            
            return isEmpty ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("StringToVisibilityConverter không hỗ trợ ConvertBack");
        }
    }

    /// <summary>
    /// Multi-value converter để combine nhiều boolean values
    /// </summary>
    public class MultiBooleanToVisibilityConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length == 0)
                return Visibility.Collapsed;

            // Kiểm tra operation type từ parameter
            string operation = parameter?.ToString()?.ToLower() ?? "and";

            bool result = operation == "and";

            foreach (var value in values)
            {
                if (value is bool boolValue)
                {
                    if (operation == "and")
                    {
                        result = result && boolValue;
                    }
                    else if (operation == "or")
                    {
                        result = result || boolValue;
                    }
                }
            }

            return result ? Visibility.Visible : Visibility.Collapsed;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("MultiBooleanToVisibilityConverter không hỗ trợ ConvertBack");
        }
    }

    /// <summary>
    /// Converter chuyển đổi Boolean thành Color cho service status
    /// </summary>
    public class BooleanToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? new SolidColorBrush(Colors.Green) : new SolidColorBrush(Colors.Gray);
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("BooleanToColorConverter không hỗ trợ ConvertBack");
        }
    }
}
