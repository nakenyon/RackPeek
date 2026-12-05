using System.Text.RegularExpressions;

namespace RackPeek.Domain.Resources;

/// <summary>
///     A resource with network interfaces that have hardware addresses. <see cref="Macs" />
///     holds them in the canonical form produced by <see cref="MacAddresses.TryNormalize" />.
/// </summary>
public interface IMacResource {
    List<string> Macs { get; set; }
}

public static partial class MacAddresses {
    [GeneratedRegex("^[0-9a-f]{2}([:-])[0-9a-f]{2}(\\1[0-9a-f]{2}){4}$", RegexOptions.IgnoreCase)]
    private static partial Regex Separated();

    [GeneratedRegex("^[0-9a-f]{4}\\.[0-9a-f]{4}\\.[0-9a-f]{4}$", RegexOptions.IgnoreCase)]
    private static partial Regex Dotted();

    [GeneratedRegex("^[0-9a-f]{12}$", RegexOptions.IgnoreCase)]
    private static partial Regex Bare();

    /// <summary>
    ///     Accepts 00:1A:2B:3C:4D:5E, 00-1a-2b-3c-4d-5e, 001a.2b3c.4d5e and 001a2b3c4d5e, and
    ///     returns the lowercase colon-separated form that Linux tools print.
    /// </summary>
    public static bool TryNormalize(string? value, out string normalized) {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var trimmed = value.Trim();

        if (!Separated().IsMatch(trimmed) && !Dotted().IsMatch(trimmed) && !Bare().IsMatch(trimmed))
            return false;

        var digits = new string(trimmed.Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant();
        normalized = string.Join(':', Enumerable.Range(0, 6).Select(i => digits.Substring(i * 2, 2)));
        return true;
    }
}
