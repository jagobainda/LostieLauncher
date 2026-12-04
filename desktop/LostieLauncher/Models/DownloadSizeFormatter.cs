using System.Globalization;

namespace LostieLauncher.Models;

internal static class DownloadSizeFormatter
{
    public static string FormatGigabytes(double gigabytes) => gigabytes >= 1
        ? $"{gigabytes.ToString("0.#", CultureInfo.InvariantCulture)} GB"
        : $"{(gigabytes * 1024).ToString("0", CultureInfo.InvariantCulture)} MB";
}
