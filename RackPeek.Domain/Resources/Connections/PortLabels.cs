using System.Globalization;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Connections;

/// <summary>
///     How a port is named to people: by its group's name when the group is named
///     (<c>Uplink</c>, or <c>LAN port 2</c> when it has several ports), otherwise counted
///     from 1 like the port grid, with its group numbered only when the device has more
///     than one. The 0-based group and index stay the address that commands take.
/// </summary>
public static class PortLabels {
    public static string Describe(PortReference port, Resource? resource) =>
        Describe(port, (resource as IPortResource)?.Ports);

    public static string Describe(PortReference port, IReadOnlyList<Port>? groups) {
        var number = port.PortIndex + 1;
        Port? group = groups != null && port.PortGroup >= 0 && port.PortGroup < groups.Count
            ? groups[port.PortGroup]
            : null;

        if (!string.IsNullOrWhiteSpace(group?.Name))
            return group.Count == 1
                ? group.Name
                : string.Create(CultureInfo.InvariantCulture, $"{group.Name} port {number}");

        return groups is { Count: > 1 } || port.PortGroup != 0
            ? string.Create(CultureInfo.InvariantCulture, $"port {number} (group {port.PortGroup + 1})")
            : string.Create(CultureInfo.InvariantCulture, $"port {number}");
    }

    public static string Describe(PortReference port, IEnumerable<Resource> resources) =>
        Describe(port, resources.FirstOrDefault(r => r.Name.Equals(port.Resource, StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    ///     What is printed on one port in a group's grid: its number, or the group's name
    ///     when that is the only port in the group.
    /// </summary>
    public static string GridLabel(Port group, int index) =>
        !string.IsNullOrWhiteSpace(group.Name) && group.Count == 1
            ? group.Name
            : (index + 1).ToString(CultureInfo.InvariantCulture);
}
