using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Diagnostics;

namespace TeensyMixer
{
    public class SegmentVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int segments && parameter is string param)
            {
                if (int.TryParse(param, out int segmentIndex))
                {
                    return segments >= segmentIndex ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class VolumeToHeightConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double volume)
            {
                double clamped = Math.Max(0, Math.Min(100, volume));
                return (clamped / 100.0) * 350;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ProcessIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string processName && !string.IsNullOrEmpty(processName))
            {
                try
                {
                    // Ищем процесс по имени
                    var processes = Process.GetProcessesByName(processName);
                    if (processes.Length > 0)
                    {
                        try
                        {
                            // Получаем путь к исполняемому файлу
                            string filePath = processes[0].MainModule.FileName;
                            if (File.Exists(filePath))
                            {
                                // Извлекаем иконку
                                using (var icon = Icon.ExtractAssociatedIcon(filePath))
                                {
                                    if (icon != null)
                                    {
                                        using (var stream = new MemoryStream())
                                        {
                                            using (var bitmap = icon.ToBitmap())
                                            {
                                                bitmap.Save(stream, ImageFormat.Png);
                                                stream.Position = 0;

                                                var bitmapImage = new BitmapImage();
                                                bitmapImage.BeginInit();
                                                bitmapImage.StreamSource = stream;
                                                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                                                bitmapImage.EndInit();
                                                bitmapImage.Freeze();
                                                return bitmapImage;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}