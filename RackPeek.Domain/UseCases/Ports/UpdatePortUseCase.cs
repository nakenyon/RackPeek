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
        string? groupName = null);
}

public class UpdatePortUseCase<T>(IResourceCollection repository) : IUpdatePortUseCase<T> where T : Resource {
    public async Task ExecuteAsync(
        string name,
        int index,
        string? type,
        double? speed,
        int? ports,
        string? poe = null,
        string? groupName = null) {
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

        if (newCount < oldCount)
            for (var i = newCount; i < oldCount; i++)
                await repository.RemoveConnectionsForPortAsync(new PortReference {
                    Resource = name,
                    PortGroup = index,
                    PortIndex = i
                });

        // Leaving --poe out keeps the group's PoE class; "none" clears it.
        var poeClass = poe == null ? nic.Poe : PoeClass.Parse(poe);
        PoeClass.ThrowIfNotSupportedOn(poeClass, nicType);

        // Leaving --name out keeps the group's name; an empty one clears it.
        nic.Name = groupName == null ? nic.Name : PortGroupName.Parse(groupName);
        nic.Type = nicType;
        nic.Speed = speed;
        nic.Count = ports;
        nic.Poe = poeClass;

        if (poeClass != null && resource is IPoeCapableResource poeCapable)
            poeCapable.Poe = true;

        await repository.UpdateAsync(resource);

        if (poeClass == null)
            await StopPoweringFromGroupAsync(resource.Name, index);
    }

    /// <summary>
    ///     A group that can no longer supply PoE cannot be powering anything, so its
    ///     cables go back to carrying data only.
    /// </summary>
    private async Task StopPoweringFromGroupAsync(string resource, int group) {
        foreach (Connection connection in await repository.GetConnectionsForResourceAsync(resource)) {
            PortReference? source = PoeLinks.SourceOf(connection);
            if (source == null
                || source.PortGroup != group
                || !source.Resource.Equals(resource, StringComparison.OrdinalIgnoreCase))
                continue;

            await repository.RemoveConnectionAsync(connection);
            connection.PoeFrom = null;
            await repository.AddConnectionAsync(connection);
        }
    }
}
