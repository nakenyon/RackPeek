using System.Globalization;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Connections;

/// <summary>
///     How a port is named to people: counted from 1, like the port grid, with its group
///     named only when the device has more than one. The 0-based group and index stay
///     the address that commands take.
/// </summary>
public static class PortLabels {
    public static string Describe(PortReference port, Resource? resource) =>
        Describe(port, (resource as IPortResource)?.Ports);

    public static string Describe(PortReference port, IReadOnlyList<Port>? groups) {
        var number = port.PortIndex + 1;

        return groups is { Count: > 1 } || port.PortGroup != 0
            ? string.Create(CultureInfo.InvariantCulture, $"port {number} (group {port.PortGroup + 1})")
            : string.Create(CultureInfo.InvariantCulture, $"port {number}");
    }

    public static string Describe(PortReference port, IEnumerable<Resource> resources) =>
        Describe(port, resources.FirstOrDefault(r => r.Name.Equals(port.Resource, StringComparison.OrdinalIgnoreCase)));
}
