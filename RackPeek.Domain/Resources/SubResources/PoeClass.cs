using System.ComponentModel.DataAnnotations;

namespace RackPeek.Domain.Resources.SubResources;

/// <summary>
///     The power a port group can supply over Ethernet. Stored lower-case on
///     <see cref="Port.Poe" />; absent means the ports carry data only.
/// </summary>
public static class PoeClass {
    public const string Poe = "poe";
    public const string PoePlus = "poe+";
    public const string PoePlusPlus = "poe++";
    public const string Passive = "passive";

    public static readonly IReadOnlyList<string> All = [Poe, PoePlus, PoePlusPlus, Passive];

    private static readonly Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase) {
        [Poe] = Poe,
        ["802.3af"] = Poe,
        ["af"] = Poe,
        [PoePlus] = PoePlus,
        ["802.3at"] = PoePlus,
        ["at"] = PoePlus,
        [PoePlusPlus] = PoePlusPlus,
        ["802.3bt"] = PoePlusPlus,
        ["bt"] = PoePlusPlus,
        [Passive] = Passive
    };

    /// <summary>
    ///     Reads a PoE class as typed. <c>none</c> or an empty value clears it (returns null).
    /// </summary>
    public static string? Parse(string value) {
        var trimmed = value.Trim();

        if (trimmed.Length == 0 || trimmed.Equals("none", StringComparison.OrdinalIgnoreCase))
            return null;

        if (_aliases.TryGetValue(trimmed, out var poeClass))
            return poeClass;

        throw new ValidationException(
            $"PoE class '{value}' is not valid. Use one of: {string.Join(", ", All)}, or none.");
    }

    public static void ThrowIfNotSupportedOn(string? poeClass, string? portType) {
        if (poeClass != null && !string.Equals(portType, "rj45", StringComparison.OrdinalIgnoreCase))
            throw new ValidationException($"PoE is only supported on rj45 ports, not '{portType}'.");
    }

    public static string Display(string poeClass) => poeClass switch {
        Poe => "PoE",
        PoePlus => "PoE+",
        PoePlusPlus => "PoE++",
        Passive => "Passive PoE",
        _ => poeClass
    };
}
