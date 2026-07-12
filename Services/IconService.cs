using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace TeensyMixer.Services;

public static class IconService
{
    public static BitmapSource? GetProcessIcon(string processName)
    {
        try
        {
            var process = Process
                .GetProcessesByName(processName)
                .FirstOrDefault();

            if (process == null)
                return null;

            string path = process.MainModule?.FileName!;

            if (!File.Exists(path))
                return null;

            Icon? icon = Icon.ExtractAssociatedIcon(path);

            if (icon == null)
                return null;

            return Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }
        catch
        {
            return null;
        }
    }
}