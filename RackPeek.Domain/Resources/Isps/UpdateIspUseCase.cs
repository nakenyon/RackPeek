using RackPeek.Domain.Helpers;
using RackPeek.Domain.Persistence;

namespace RackPeek.Domain.Resources.Isps;

public class UpdateIspUseCase(IResourceCollection repository) : IUseCase {
    public async Task ExecuteAsync(
        string name,
        string? plan = null,
        int? downloadMbps = null,
        int? uploadMbps = null,
        string? notes = null
    ) {
        name = Normalize.HardwareName(name);
        ThrowIfInvalid.ResourceName(name);

        var isp = await repository.GetByNameAsync(name) as Isp;
        if (isp == null)
            throw new InvalidOperationException($"ISP '{name}' not found.");

        if (!string.IsNullOrWhiteSpace(plan))
            isp.Plan = plan;
        if (downloadMbps.HasValue)
            isp.DownloadMbps = downloadMbps.Value;
        if (uploadMbps.HasValue)
            isp.UploadMbps = uploadMbps.Value;
        if (notes != null) isp.Notes = notes;
        await repository.UpdateAsync(isp);
    }
}
