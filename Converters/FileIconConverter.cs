using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Drawing;

namespace ShowroomDualScreenPlayer.Converters
{
    // Converts a file path to a BitmapSource using the associated system icon.
    // Falls back to a bundled default image if extraction fails.
    public class FileIconConverter : IValueConverter
    {
        private const string DefaultRelativePath = "pack://application:,,,/Images/video_default.png";

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value is string path && !string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    using var icon = Icon.ExtractAssociatedIcon(path);
                    if (icon != null)
                    {
                        var bmp = Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle,
                            System.Windows.Int32Rect.Empty,
                            BitmapSizeOptions.FromWidthAndHeight(80, 80));
                        bmp.Freeze();
                        return bmp;
                    }
                }
            }
            catch
            {
                // ignore and fall back
            }

            try
            {
                return new BitmapImage(new Uri(DefaultRelativePath, UriKind.Absolute));
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
