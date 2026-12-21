using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Cameras;

public class UpdateCameraUseCase(IResourceCollection repository) : IUseCase {
    public async Task ExecuteAsync(
        string name,
        string? model = null,
        string? resolution = null,
        string? notes = null
    ) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        var camera = await repository.GetByNameAsync(name) as Camera;
        if (camera == null)
            throw new NotFoundException($"Camera '{name}' not found.");

        if (!string.IsNullOrWhiteSpace(model))
            camera.Model = model.Trim();
        if (!string.IsNullOrWhiteSpace(resolution))
            camera.Resolution = resolution.Trim();
        if (notes != null) camera.Notes = notes;
        await repository.UpdateAsync(camera);
    }
}
