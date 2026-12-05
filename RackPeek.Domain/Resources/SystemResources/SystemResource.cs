using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.SystemResources;

public class SystemResource : Resource, IDriveResource, IIpResource, IMacResource {
    public const string KindLabel = "System";

    public static readonly string[] ValidSystemTypes =
    [
        "baremetal",
        "hypervisor",
        "vm",
        "container",
        "embedded",
        "cloud",
        "cluster",
        "other"
    ];

    public string? Type { get; set; }
    public string? Os { get; set; }
    public int? Cores { get; set; }
    public double? Ram { get; set; }

    public List<string> Ips { get; set; } = new();
    public List<string> Macs { get; set; } = new();
    public List<Drive>? Drives { get; set; }
}
