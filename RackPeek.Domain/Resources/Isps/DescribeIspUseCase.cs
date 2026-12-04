using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Isps;

public record IspDescription(
    string Name,
    string? Plan,
    int? DownloadMbps,
    int? UploadMbps,
    string PortSummary,
    Dictionary<string, string> Labels
);

public class DescribeIspUseCase(IResourceCollection repository) : IUseCase {
    public async Task<IspDescription> ExecuteAsync(string name) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        var isp = await repository.GetByNameAsync(name) as Isp;
        if (isp == null)
            throw new NotFoundException($"Isp '{name}' not found.");

        return new IspDescription(
            isp.Name,
            isp.Plan,
            isp.DownloadMbps,
            isp.UploadMbps,
            PortSummaries.Describe(isp.Ports),
            isp.Labels
        );
    }
}
