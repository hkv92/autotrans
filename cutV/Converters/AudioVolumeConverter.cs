using System;
using System.Globalization;
using System.Windows.Data;

namespace cutV
{
    /// <summary>
    /// Converter để hiển thị âm lượng audio: -60dB → "-∞ dB", còn lại → "{value} dB"
    /// </summary>
    public class AudioVolumeConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length > 0 && values[0] is double volume)
            {
                if (volume <= -60)
                {
                    return "-∞ dB";
                }
                return $"{volume:F0} dB";
            }
            return "0 dB";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

