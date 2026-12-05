using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Macs;

public interface IRemoveMacUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    /// <summary>Removes a MAC address from the resource. No-op if it is not present.</summary>
    Task ExecuteAsync(string name, string mac);
}

public class RemoveMacUseCase<T>(IResourceCollection repo) : IRemoveMacUseCase<T>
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

        if (macResource.Macs.RemoveAll(m => string.Equals(m, mac, StringComparison.OrdinalIgnoreCase)) == 0)
            return;

        await repo.UpdateAsync(resource);
    }
}
