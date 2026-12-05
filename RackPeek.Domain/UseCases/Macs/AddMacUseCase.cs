using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Macs;

public interface IAddMacUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    /// <summary>Adds a MAC address to the resource. Adding one it already has is a no-op.</summary>
    Task ExecuteAsync(string name, string mac);
}

public class AddMacUseCase<T>(IResourceCollection repo) : IAddMacUseCase<T>
    where T : Resource {
    public async Task ExecuteAsync(string name, string mac) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);
        ThrowIfInvalid.MacAddress(mac);
        mac = Normalize.MacAddress(mac);

        Resource? resource = await repo.GetByNameAsync(name);
        if (resource is null)
            throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IMacResource macResource)
            throw new InvalidOperationException($"Resource '{name}' cannot have MAC addresses.");

        if (macResource.Macs.Contains(mac, StringComparer.OrdinalIgnoreCase))
            return;

        macResource.Macs.Add(mac);

        await repo.UpdateAsync(resource);
    }
}
