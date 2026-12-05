using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;
using RackPeek.Domain.Resources;

namespace RackPeek.Domain.UseCases.Macs;

public interface IListMacsUseCase<T> : IResourceUseCase<T>
    where T : Resource {
    Task<IReadOnlyList<string>> ExecuteAsync(string name);
}

public class ListMacsUseCase<T>(IResourceCollection repo) : IListMacsUseCase<T>
    where T : Resource {
    public async Task<IReadOnlyList<string>> ExecuteAsync(string name) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        Resource? resource = await repo.GetByNameAsync(name);
        if (resource is null)
            throw new NotFoundException($"Resource '{name}' not found.");

        if (resource is not IMacResource macResource)
            throw new InvalidOperationException($"Resource '{name}' cannot have MAC addresses.");

        return macResource.Macs.ToList();
    }
}
