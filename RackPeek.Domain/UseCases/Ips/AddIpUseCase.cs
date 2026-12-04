using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Ips;

public interface IAddIpUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    /// <summary>
    ///     Adds an IPv4 or IPv6 address to the resource. Adding an address it already has is a no-op.
    ///     When <paramref name="primary" /> is set the address becomes the first (primary) entry.
    /// </summary>
    Task ExecuteAsync(string name, string ip, bool primary = false);
}

public class AddIpUseCase<T>(IResourceCollection repo) : IAddIpUseCase<T>
    where T : Resource {
    public async Task ExecuteAsync(string name, string ip, bool primary = false) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);
        ThrowIfInvalid.IpAddress(ip);
        ip = Normalize.IpAddress(ip);

        Resource? resource = await repo.GetByNameAsync(name);
        if (resource is null)
            throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IIpResource ipResource)
            throw new InvalidOperationException($"Resource '{name}' cannot have IP addresses.");

        var existing = ipResource.Ips.FindIndex(i => string.Equals(i, ip, StringComparison.OrdinalIgnoreCase));

        if (existing >= 0 && !(primary && existing != 0))
            return;

        if (existing >= 0)
            ipResource.Ips.RemoveAt(existing);

        if (primary)
            ipResource.Ips.Insert(0, ip);
        else
            ipResource.Ips.Add(ip);

        await repo.UpdateAsync(resource);
    }
}
