using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Isps;

public class Isp : Hardware.Hardware, IPortResource {
    public const string KindLabel = "Isp";
    public string? Plan { get; set; }
    public int? DownloadMbps { get; set; }
    public int? UploadMbps { get; set; }
    public List<Port>? Ports { get; set; }
}
