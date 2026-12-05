namespace RackPeek.Domain.Resources.Hardware;

public abstract class Hardware : Resource, IIpResource, IMacResource {
    public List<string> Ips { get; set; } = new();
    public List<string> Macs { get; set; } = new();
}
