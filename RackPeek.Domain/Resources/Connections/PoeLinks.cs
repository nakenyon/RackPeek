using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Connections;

/// <summary>
///     A cable that carries Power over Ethernet: <see cref="Source" /> supplies it at
///     <see cref="PoeClass" />, <see cref="Powered" /> draws it. The port labels are
///     <see cref="PortLabels" /> names for showing to people.
/// </summary>
public sealed record PoeLink(
    PortReference Source,
    string PoeClass,
    PortReference Powered,
    string? Label,
    string SourcePortLabel,
    string PoweredPortLabel);

public static class PoeLinks {
    public const string EndA = "a";
    public const string EndB = "b";

    public static PortReference? SourceOf(Connection connection) => connection.PoeFrom switch {
        EndA => connection.A,
        EndB => connection.B,
        _ => null
    };

    public static PortReference? PoweredEndOf(Connection connection) => connection.PoeFrom switch {
        EndA => connection.B,
        EndB => connection.A,
        _ => null
    };

    public static Port? GroupOf(IEnumerable<Resource> resources, PortReference port) {
        Resource? resource = resources.FirstOrDefault(r => r.Name.Equals(port.Resource, StringComparison.OrdinalIgnoreCase));

        if (resource is not IPortResource { Ports: { } ports } || port.PortGroup < 0 || port.PortGroup >= ports.Count)
            return null;

        return ports[port.PortGroup];
    }

    /// <summary>
    ///     Every cable marked as carrying PoE whose supplying port can still supply it. A
    ///     cable whose source port lost PoE is not reported as powering anything.
    /// </summary>
    public static IReadOnlyList<PoeLink> Build(IReadOnlyList<Resource> resources, IEnumerable<Connection> connections) {
        var links = new List<PoeLink>();

        foreach (Connection connection in connections) {
            PortReference? source = SourceOf(connection);
            PortReference? powered = PoweredEndOf(connection);
            if (source == null || powered == null)
                continue;

            if (GroupOf(resources, source) is not { Poe: { } poeClass } group
                || !PoePorts.Supplies(group, source.PortIndex))
                continue;

            links.Add(new PoeLink(
                source,
                poeClass,
                powered,
                connection.Label,
                PortLabels.Describe(source, resources),
                PortLabels.Describe(powered, resources)));
        }

        return links;
    }
}

public interface IGetPoeLinksUseCase {
    Task<IReadOnlyList<PoeLink>> ExecuteAsync(string? resource = null);
}

public class GetPoeLinksUseCase(IResourceCollection repository) : IGetPoeLinksUseCase {
    public async Task<IReadOnlyList<PoeLink>> ExecuteAsync(string? resource = null) {
        (IReadOnlyList<Resource> resources, IReadOnlyList<Connection> connections) =
            await repository.GetInventorySnapshotAsync();

        IReadOnlyList<PoeLink> links = PoeLinks.Build(resources, connections);

        if (string.IsNullOrWhiteSpace(resource))
            return links;

        var name = resource.Trim();
        return links
            .Where(l => l.Source.Resource.Equals(name, StringComparison.OrdinalIgnoreCase)
                        || l.Powered.Resource.Equals(name, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
