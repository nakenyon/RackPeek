using System.ComponentModel.DataAnnotations;
using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.UseCases.Ports;

public interface IAddPortUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    public Task ExecuteAsync(
        string name,
        string? type,
        double? speed,
        int? ports,
        string? poe = null,
        string? groupName = null,
        string? poePorts = null);
}

public class AddPortUseCase<T>(IResourceCollection repository) : IAddPortUseCase<T> where T : Resource {
    public async Task ExecuteAsync(
        string name,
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

        var poeClass = poe == null ? null : PoeClass.Parse(poe);
        PoeClass.ThrowIfNotSupportedOn(poeClass, nicType);

        List<int>? supplyingPorts = poePorts == null ? null : PoePorts.Parse(poePorts, ports);
        if (supplyingPorts != null && poeClass == null)
            throw new ValidationException("Give the port group a PoE class before choosing which ports supply it.");

        var portGroupName = groupName == null ? null : PortGroupName.Parse(groupName);

        T resource = await repository.GetByNameAsync<T>(name)
                     ?? throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IPortResource pr) throw new NotFoundException($"Resource '{name}' not found.");

        pr.Ports ??= new List<Port>();
        pr.Ports.Add(new Port {
            Name = portGroupName,
            Type = nicType,
            Speed = speed,
            Count = ports,
            Poe = poeClass,
            PoePorts = supplyingPorts
        });

        if (poeClass != null && resource is IPoeCapableResource poeCapable)
            poeCapable.Poe = true;
        await repository.UpdateAsync(resource);
    }
}
