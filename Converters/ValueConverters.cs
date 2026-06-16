// =============================================================================
// HypoxiaMonitor - ValueConverters.cs (Build-Ready)
// Kumpulan IValueConverter untuk binding di XAML
// =============================================================================

using System.Globalization;

namespace HypoxiaMonitor.Converters
{
    /// <summary>Membalik nilai boolean.</summary>
    public class InvertBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b && !b;
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b && !b;
    }

    /// <summary>
    /// Mengkonversi boolean (IsPasswordVisible) ke teks label tombol show/hide.
    /// True (visible) = "🙈" | False (hidden) = "👁"
    /// </summary>
    public class BoolToEyeTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true ? "🙈" : "👁";
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>Warna latar kartu role berdasarkan status terpilih.</summary>
    public class BoolToRoleBgConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true
                ? Color.FromArgb("#0D2035")
                : Color.FromArgb("#0A1A2E");
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>Warna border kartu role berdasarkan status terpilih.</summary>
    public class BoolToRoleBorderConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true
                ? Color.FromArgb("#00D4FF")
                : Color.FromArgb("#1E3550");
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>Warna teks pesan scan: hijau jika selesai, abu jika belum.</summary>
    public class BoolToScanMsgColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true
                ? Color.FromArgb("#00E676")
                : Color.FromArgb("#7B9BB5");
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
