using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Isps;

public record IspHardwareReport(
    IReadOnlyList<IspHardwareRow> Isps
);

public record IspHardwareRow(
    string Name,
    string Plan,
    int DownloadMbps,
    int UploadMbps
);

public class IspHardwareReportUseCase(IResourceCollection repository) : IUseCase {
    public async Task<IspHardwareReport> ExecuteAsync() {
        IReadOnlyList<Isp> isps = await repository.GetAllOfTypeAsync<Isp>();

        var rows = isps.Select(isp => new IspHardwareRow(
            isp.Name,
            isp.Plan ?? "Unknown",
            isp.DownloadMbps ?? 0,
            isp.UploadMbps ?? 0
        )).ToList();

        return new IspHardwareReport(rows);
    }
}
