using System.ComponentModel.DataAnnotations;
using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Connections;

public interface IAddConnectionUseCase {
    Task ExecuteAsync(
        PortReference a,
        PortReference b,
        string? label = null,
        string? notes = null,
        bool poe = false,
        string? poeFrom = null);
}

public class AddConnectionUseCase(IResourceCollection repository)
    : IAddConnectionUseCase {
    public async Task ExecuteAsync(
        PortReference a,
        PortReference b,
        string? label,
        string? notes,
        bool poe = false,
        string? poeFrom = null) {
        a.Resource = Normalize.HardwareName(a.Resource);
        b.Resource = Normalize.HardwareName(b.Resource);

        ThrowIfInvalid.ResourceName(a.Resource);
        ThrowIfInvalid.ResourceName(b.Resource);

        if (a.Matches(b))
            throw new InvalidOperationException(
                "Cannot connect a port to itself.");

        (a.Resource, Port groupA) = await ResolveAsync(a);
        (b.Resource, Port groupB) = await ResolveAsync(b);

        var poeSource = ResolvePoeSource(
            poe,
            poeFrom,
            PoePorts.Supplies(groupA, a.PortIndex),
            PoePorts.Supplies(groupB, b.PortIndex));

        // Overwrite behavior:
        // each PortReference may appear in only one connection,
        // so remove any existing connection involving either endpoint.
        await repository.RemoveConnectionsForPortAsync(a);
        await repository.RemoveConnectionsForPortAsync(b);

        var connection = new Connection {
            A = a,
            B = b,
            Label = label,
            Notes = notes,
            PoeFrom = poeSource
        };

        await repository.AddConnectionAsync(connection);
    }

    /// <summary>
    ///     A cable only carries PoE when asked to. The supplying end must be on a port
    ///     that can supply it; when only one end is, that end is the source, and when
    ///     both are (an uplink between PoE switches) the caller has to say which.
    /// </summary>
    private static string? ResolvePoeSource(bool poe, string? poeFrom, bool aSupplies, bool bSupplies) {
        if (!poe && string.IsNullOrWhiteSpace(poeFrom))
            return null;

        if (!string.IsNullOrWhiteSpace(poeFrom)) {
            var end = poeFrom.Trim().ToLowerInvariant();
            if (end is not (PoeLinks.EndA or PoeLinks.EndB))
                throw new ValidationException($"PoE source '{poeFrom}' is not valid. Use a or b.");

            if (!(end == PoeLinks.EndA ? aSupplies : bSupplies))
                throw new ValidationException(
                    $"End {end} is not on a PoE-capable port. Give its port group a PoE class that includes this port first.");

            return end;
        }

        return (aSupplies, bSupplies) switch {
            (true, false) => PoeLinks.EndA,
            (false, true) => PoeLinks.EndB,
            (false, false) => throw new ValidationException(
                "Neither end is on a PoE-capable port. Give the supplying port group a PoE class that includes this port first."),
            _ => throw new ValidationException(
                "Both ends are on PoE-capable ports. Say which end supplies power (a or b).")
        };
    }

    private async Task<(string Name, Port Group)> ResolveAsync(PortReference port) {
        Resource resource =
            await repository.GetByNameAsync<Resource>(port.Resource)
            ?? throw new NotFoundException($"Resource '{port.Resource}' not found.");

        if (resource is not IPortResource pr || pr.Ports == null)
            throw new InvalidOperationException($"Resource '{port.Resource}' has no ports.");

        if (port.PortGroup < 0 || port.PortGroup >= pr.Ports.Count)
            throw new NotFoundException($"Port group {port.PortGroup} not found.");

        Port group = pr.Ports[port.PortGroup];

        if (port.PortIndex < 0 || port.PortIndex >= (group.Count ?? 0))
            throw new NotFoundException($"Port index {port.PortIndex} not found.");

        return (resource.Name, group);
    }
}
