using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Ips;

public interface IRemoveIpUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    /// <summary>Removes an address from the resource. No-op if it is not present.</summary>
    Task ExecuteAsync(string name, string ip);
}

public class RemoveIpUseCase<T>(IResourceCollection repo) : IRemoveIpUseCase<T>
    where T : Resource {
    public async Task ExecuteAsync(string name, string ip) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);
        ThrowIfInvalid.IpAddress(ip);
        ip = Normalize.IpAddress(ip);

        Resource? resource = await repo.GetByNameAsync(name);
        if (resource is null)
            throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IIpResource ipResource)
            throw new InvalidOperationException($"Resource '{name}' cannot have IP addresses.");

        if (ipResource.Ips.RemoveAll(i => string.Equals(i, ip, StringComparison.OrdinalIgnoreCase)) == 0)
            return;

        await repo.UpdateAsync(resource);
    }
}
