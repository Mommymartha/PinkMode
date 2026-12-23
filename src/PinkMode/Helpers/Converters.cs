using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PinkMode.Models;

namespace PinkMode.Helpers
{
    public class BoolToVisibilityConverter : IValueConverter
    {
        public bool Invert { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool flag = value is bool b && b;
            if (Invert)
            {
                flag = !flag;
            }
            return flag ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool visible = value is Visibility v && v == Visibility.Visible;
            return Invert ? !visible : visible;
        }
    }

    public class NonEmptyStringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string s = value as string;
            return string.IsNullOrWhiteSpace(s) ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class ImagePathToBitmapConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string path = value as string;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; // Avoid locking file on disk!
                bitmap.DecodePixelWidth = 520;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class StepStatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is StepStatus status)
            {
                switch (status)
                {
                    case StepStatus.Succeeded:
                        return new SolidColorBrush(Color.FromRgb(0x6E, 0xE7, 0xB7));
                    case StepStatus.Warning:
                        return new SolidColorBrush(Color.FromRgb(0xFC, 0xD3, 0x4D));
                    case StepStatus.Failed:
                        return new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85));
                    case StepStatus.RolledBack:
                        return new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
                    case StepStatus.Running:
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0xC2));
                    case StepStatus.Skipped:
                        return new SolidColorBrush(Color.FromRgb(0xC4, 0xA4, 0xB5));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0x9E, 0x7B, 0x8C));
                }
            }
            return Brushes.LightGray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class StepStatusToGlyphConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is StepStatus status)
            {
                switch (status)
                {
                    case StepStatus.Succeeded: return "✓";
                    case StepStatus.Warning: return "!";
                    case StepStatus.Failed: return "✕";
                    case StepStatus.RolledBack: return "↺";
                    case StepStatus.Running: return "●";
                    case StepStatus.Skipped: return "–";
                    default: return "○";
                }
            }
            return "○";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class LogLevelToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is LogLevel level)
            {
                switch (level)
                {
                    case LogLevel.Success:
                        return new SolidColorBrush(Color.FromRgb(0x6E, 0xE7, 0xB7));
                    case LogLevel.Warning:
                        return new SolidColorBrush(Color.FromRgb(0xFC, 0xD3, 0x4D));
                    case LogLevel.Error:
                        return new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0xF6, 0xC6, 0xDD));
                }
            }
            return Brushes.White;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class SupportLevelToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is SupportLevel level)
            {
                switch (level)
                {
                    case SupportLevel.Supported:
                        return new SolidColorBrush(Color.FromRgb(0x16, 0x3D, 0x31));
                    case SupportLevel.PartiallySupported:
                        return new SolidColorBrush(Color.FromRgb(0x45, 0x30, 0x10));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0x44, 0x19, 0x2B));
                }
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class SupportLevelToForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is SupportLevel level)
            {
                switch (level)
                {
                    case SupportLevel.Supported:
                        return new SolidColorBrush(Color.FromRgb(0x6E, 0xE7, 0xB7));
                    case SupportLevel.PartiallySupported:
                        return new SolidColorBrush(Color.FromRgb(0xFC, 0xD3, 0x4D));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0x99, 0xC8));
                }
            }
            return Brushes.White;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class EqualityToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b && b && parameter != null)
            {
                if (targetType.IsEnum)
                {
                    return Enum.Parse(targetType, parameter.ToString());
                }
                return parameter.ToString();
            }
            return Binding.DoNothing;
        }
    }

    public class FileSizeFormatterConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            long bytes = 0;
            if (value is long l) bytes = l;
            else if (value is int i) bytes = i;

            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " MB";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
