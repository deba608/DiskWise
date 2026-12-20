using System.Globalization;

namespace DiskWise.Core;

/// <summary>Writes sizes the way Windows does: 1 KB is 1,024 bytes.</summary>
public static class SizeText
{
    public const string NotAvailable = "Not available";

    private static readonly string[] Units = ["bytes", "KB", "MB", "GB", "TB", "PB"];

    public static string Format(long? bytes, IFormatProvider? culture = null)
    {
        if (bytes is not { } value)
        {
            return NotAvailable;
        }

        double size = value;
        var unit = 0;

        // Move up at 1023.5 so that rounding never produces "1,024 MB".
        while (size >= 1023.5 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var format = unit >= 3 ? "N1" : "N0";
        return $"{size.ToString(format, culture ?? CultureInfo.CurrentCulture)} {Units[unit]}";
    }
}
