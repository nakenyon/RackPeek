using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SubResources;

namespace RackPeek.Domain.Resources.Cameras;

public class Camera : Hardware.Hardware, IPortResource {
    public const string KindLabel = "Camera";
    public string? Model { get; set; }
    public string? Resolution { get; set; }
    public List<Port>? Ports { get; set; }
}
