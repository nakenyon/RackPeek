using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace RackPeek.Domain.Resources.SubResources;

/// <summary>
///     Which ports of a PoE-capable group supply power, kept on <see cref="Port.PoePorts" />
///     as port numbers counted from 1, as printed on the device. Absent means all of them.
/// </summary>
public static class PoePorts {
    public const string All = "all";

    public static bool Supplies(Port group, int portIndex) =>
        group.Poe != null && (group.PoePorts == null || group.PoePorts.Contains(portIndex + 1));

    /// <summary>
    ///     Reads port numbers and ranges as typed, such as <c>2</c> or <c>1,3-4</c>.
    ///     <c>all</c> or an empty value means every port (returns null).
    /// </summary>
    public static List<int>? Parse(string value, int? count) {
        var trimmed = value.Trim();

        if (trimmed.Length == 0 || trimmed.Equals(All, StringComparison.OrdinalIgnoreCase))
            return null;

        var numbers = new SortedSet<int>();

        foreach (var part in trimmed.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) {
            var bounds = part.Split('-', StringSplitOptions.TrimEntries);

            if (bounds.Length > 2
                || !int.TryParse(bounds[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                || !int.TryParse(bounds[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var last)
                || first > last)
                throw new ValidationException(
                    $"PoE ports '{value}' are not valid. Give port numbers or ranges, such as 2 or 1,3-4, or all.");

            for (var number = first; number <= last; number++)
                numbers.Add(number);
        }

        if (numbers.Count == 0)
            throw new ValidationException("Give at least one PoE port, or all.");

        if (numbers.Min < 1 || (count is { } total && numbers.Max > total))
            throw new ValidationException(
                $"PoE ports must be between 1 and {count?.ToString(CultureInfo.InvariantCulture) ?? "the port count"}.");

        return numbers.ToList();
    }

    /// <summary>The form <see cref="Parse" /> reads back: <c>all</c>, or numbers and ranges.</summary>
    public static string Format(IReadOnlyList<int>? ports) =>
        ports == null ? All : string.Join(",", Ranges(ports));

    /// <summary>How the ports are named to people: <c>port 2</c> or <c>ports 1, 3–4</c>.</summary>
    public static string Describe(IReadOnlyList<int> ports) =>
        ports.Count == 1
            ? string.Create(CultureInfo.InvariantCulture, $"port {ports[0]}")
            : $"ports {string.Join(", ", Ranges(ports)).Replace('-', '–')}";

    /// <summary>The PoE class, and which ports supply it when not all do: <c>PoE+ · port 2</c>.</summary>
    public static string Badge(Port group) =>
        group.Poe == null
            ? string.Empty
            : group.PoePorts == null
                ? PoeClass.Display(group.Poe)
                : $"{PoeClass.Display(group.Poe)} · {Describe(group.PoePorts)}";

    private static IEnumerable<string> Ranges(IReadOnlyList<int> ports) {
        var sorted = ports.Distinct().Order().ToList();

        for (var i = 0; i < sorted.Count; i++) {
            var start = sorted[i];
            while (i + 1 < sorted.Count && sorted[i + 1] == sorted[i] + 1)
                i++;

            yield return sorted[i] == start
                ? start.ToString(CultureInfo.InvariantCulture)
                : string.Create(CultureInfo.InvariantCulture, $"{start}-{sorted[i]}");
        }
    }
}
