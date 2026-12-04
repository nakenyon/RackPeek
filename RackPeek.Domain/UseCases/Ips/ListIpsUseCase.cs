using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Ips;

public interface IListIpsUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    /// <summary>Returns the resource's addresses in order; the first is the primary address.</summary>
    Task<IReadOnlyList<string>> ExecuteAsync(string name);
}

public class ListIpsUseCase<T>(IResourceCollection repo) : IListIpsUseCase<T>
    where T : Resource {
    public async Task<IReadOnlyList<string>> ExecuteAsync(string name) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        Resource? resource = await repo.GetByNameAsync(name);
        if (resource is null)
            throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IIpResource ipResource)
            throw new InvalidOperationException($"Resource '{name}' cannot have IP addresses.");

        return ipResource.Ips.ToList();
    }
}
