using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace RackPeek.Domain.Resources.SubResources;

/// <summary>
///     How port speeds are typed and shown. <see cref="Port.Speed" /> is always kept in
///     Gbps; speeds below 1 Gbps are shown in Mbps.
/// </summary>
public static class PortSpeed {
    private const double _mbpsPerGbps = 1000;

    /// <summary>
    ///     Reads a speed as typed, such as <c>100M</c>, <c>100 Mbps</c> or <c>2.5G</c>, into
    ///     Gbps. A number without a unit is Gbps.
    /// </summary>
    public static double Parse(string value) {
        var trimmed = value.Trim();
        var unitStart = trimmed.Length;
        while (unitStart > 0 && !char.IsAsciiDigit(trimmed[unitStart - 1]))
            unitStart--;

        var isMbps = false;
        var isValid = double.TryParse(
            trimmed[..unitStart], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number);

        switch (trimmed[unitStart..].Trim().ToLowerInvariant()) {
            case "" or "g" or "gb" or "gbps" or "gb/s":
                break;
            case "m" or "mb" or "mbps" or "mb/s":
                isMbps = true;
                break;
            default:
                isValid = false;
                break;
        }

        if (!isValid)
            throw new ValidationException(
                $"Port speed '{value}' is not valid. Give a speed such as 100M, 1G or 2.5G; a plain number is Gbps.");

        return isMbps ? FromMbps(number) : number;
    }

    public static bool IsShownInMbps(double gbps) => gbps is > 0 and < 1;

    public static double FromMbps(double mbps) => mbps / _mbpsPerGbps;

    public static double ToMbps(double gbps) => Math.Round(gbps * _mbpsPerGbps, 6);

    /// <summary>The speed in full: <c>100 Mbps</c> or <c>2.5 Gbps</c>.</summary>
    public static string Format(double? gbps) =>
        gbps is { } speed ? $"{Number(speed)} {(IsShownInMbps(speed) ? "Mbps" : "Gbps")}" : "unknown speed";

    /// <summary>The speed for tables: <c>100M</c> or <c>2.5G</c>.</summary>
    public static string Abbreviate(double gbps) => $"{Number(gbps)}{(IsShownInMbps(gbps) ? "M" : "G")}";

    private static string Number(double gbps) =>
        (IsShownInMbps(gbps) ? ToMbps(gbps) : gbps).ToString(CultureInfo.InvariantCulture);
}
