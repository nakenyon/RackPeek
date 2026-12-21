using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Cameras;

public record CameraHardwareReport(
    IReadOnlyList<CameraHardwareRow> Cameras
);

public record CameraHardwareRow(
    string Name,
    string Model,
    string Resolution,
    string Ip
);

public class CameraHardwareReportUseCase(IResourceCollection repository) : IUseCase {
    public async Task<CameraHardwareReport> ExecuteAsync() {
        IReadOnlyList<Camera> cameras = await repository.GetAllOfTypeAsync<Camera>();

        var rows = cameras.Select(camera => new CameraHardwareRow(
            camera.Name,
            camera.Model ?? "Unknown",
            camera.Resolution ?? "Unknown",
            camera.IpList() ?? "Unknown"
        )).ToList();

        return new CameraHardwareReport(rows);
    }
}
