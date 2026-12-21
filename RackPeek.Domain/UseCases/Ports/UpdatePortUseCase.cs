using System.ComponentModel.DataAnnotations;
using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.Connections;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.UseCases.Ports;

public interface IUpdatePortUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    public Task ExecuteAsync(
        string name,
        int index,
        string? type,
        double? speed,
        int? ports,
        string? poe = null,
        string? groupName = null,
        string? poePorts = null);
}

public class UpdatePortUseCase<T>(IResourceCollection repository) : IUpdatePortUseCase<T> where T : Resource {
    public async Task ExecuteAsync(
        string name,
        int index,
        string? type,
        double? speed,
        int? ports,
        string? poe = null,
        string? groupName = null,
        string? poePorts = null) {
        // ToDo pass in properties as inputs, construct the entity in the usecase, ensure optional inputs are nullable
        // ToDo validate / normalize all inputs

        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        var nicType = Normalize.NicType(type ?? string.Empty);
        ThrowIfInvalid.NicType(nicType);

        T resource = await repository.GetByNameAsync<T>(name)
                     ?? throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IPortResource pr) throw new NotFoundException($"Resource '{name}' not found.");

        if (pr.Ports == null || index < 0 || index >= pr.Ports.Count)
            throw new NotFoundException($"Port index {index} not found on '{name}'.");

        Port nic = pr.Ports[index];

        var oldCount = nic.Count ?? 0;
        var newCount = ports ?? oldCount;

        // Leaving --poe out keeps the group's PoE class; "none" clears it.
        var poeClass = poe == null ? nic.Poe : PoeClass.Parse(poe);
        PoeClass.ThrowIfNotSupportedOn(poeClass, nicType);

        List<int>? supplyingPorts = SupplyingPorts(nic, poeClass, poePorts, newCount);
        if (supplyingPorts is { Count: 0 }) {
            poeClass = null;
            supplyingPorts = null;
        }

        // Leaving --name out keeps the group's name; an empty one clears it.
        var portGroupName = groupName == null ? nic.Name : PortGroupName.Parse(groupName);

        if (newCount < oldCount)
            for (var i = newCount; i < oldCount; i++)
                await repository.RemoveConnectionsForPortAsync(new PortReference {
                    Resource = name,
                    PortGroup = index,
                    PortIndex = i
                });

        nic.Name = portGroupName;
        nic.Type = nicType;
        nic.Speed = speed;
        nic.Count = ports;
        nic.Poe = poeClass;
        nic.PoePorts = supplyingPorts;

        if (nic.Poe != null && resource is IPoeCapableResource poeCapable)
            poeCapable.Poe = true;

        await repository.UpdateAsync(resource);

        await StopPoweringFromPortsThatNoLongerSupplyAsync(resource.Name, index, nic);
    }

    /// <summary>
    ///     Leaving --poe-ports out keeps the group's list, less any port numbers past its
    ///     new count. A list that ends up empty leaves no port supplying PoE, so the
    ///     caller clears the group's PoE class.
    /// </summary>
    private static List<int>? SupplyingPorts(Port nic, string? poeClass, string? poePorts, int count) {
        if (poePorts == null)
            return poeClass == null ? null : nic.PoePorts?.Where(n => n <= count).ToList();

        List<int>? parsed = PoePorts.Parse(poePorts, count);
        if (parsed != null && poeClass == null)
            throw new ValidationException("Give the port group a PoE class before choosing which ports supply it.");

        return parsed;
    }

    /// <summary>
    ///     A port that can no longer supply PoE cannot be powering anything, so its
    ///     cables go back to carrying data only.
    /// </summary>
    private async Task StopPoweringFromPortsThatNoLongerSupplyAsync(string resource, int group, Port nic) {
        foreach (Connection connection in await repository.GetConnectionsForResourceAsync(resource)) {
            PortReference? source = PoeLinks.SourceOf(connection);
            if (source == null
                || source.PortGroup != group
                || !source.Resource.Equals(resource, StringComparison.OrdinalIgnoreCase)
                || PoePorts.Supplies(nic, source.PortIndex))
                continue;

            await repository.RemoveConnectionAsync(connection);
            connection.PoeFrom = null;
            await repository.AddConnectionAsync(connection);
        }
    }
}
