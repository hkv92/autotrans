using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace cutV.Converters
{
    /// <summary>
    /// Converter để ẩn ComboBox items khi giá trị là empty/null/whitespace
    /// </summary>
    public class EmptyStringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string stringValue)
            {
                return string.IsNullOrWhiteSpace(stringValue) ? Visibility.Collapsed : Visibility.Visible;
            }
            
            // Nếu value là null
            return value == null ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("EmptyStringToVisibilityConverter không support ConvertBack");
        }
    }

    /// <summary>
    /// Converter để filter collection, loại bỏ empty items
    /// </summary>
    public class FilterEmptyStringsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is System.Collections.IEnumerable enumerable && !(value is string))
            {
                var filteredItems = new System.Collections.ObjectModel.ObservableCollection<string>();
                
                foreach (var item in enumerable)
                {
                    if (item is string stringItem && !string.IsNullOrWhiteSpace(stringItem))
                    {
                        filteredItems.Add(stringItem);
                    }
                }
                
                // Log để debug
                System.Diagnostics.Debug.WriteLine($"FilterEmptyStringsConverter: Original count = {(value as System.Collections.ICollection)?.Count ?? 0}, Filtered count = {filteredItems.Count}");
                
                return filteredItems;
            }
            
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("FilterEmptyStringsConverter không support ConvertBack");
        }
    }
}