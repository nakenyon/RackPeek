using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Cameras;

public record CameraDescription(
    string Name,
    string? Model,
    string? Resolution,
    string PortSummary,
    Dictionary<string, string> Labels
);

public class DescribeCameraUseCase(IResourceCollection repository) : IUseCase {
    public async Task<CameraDescription> ExecuteAsync(string name) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        var camera = await repository.GetByNameAsync(name) as Camera;
        if (camera == null)
            throw new NotFoundException($"Camera '{name}' not found.");

        return new CameraDescription(
            camera.Name,
            camera.Model,
            camera.Resolution,
            PortSummaries.Describe(camera.Ports),
            camera.Labels
        );
    }
}
