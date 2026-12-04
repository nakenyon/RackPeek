namespace RackPeek.Domain.Resources.Hardware;

public abstract class Hardware : Resource, IIpResource {
    public List<string> Ips { get; set; } = new();
}
