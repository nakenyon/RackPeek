using System.Net;
using System.Net.Sockets;

namespace RackPeek.Domain.Resources;

/// <summary>
///     A resource that can be addressed on a network. <see cref="Ips" /> holds any mix of
///     IPv4 and IPv6 addresses; the first entry is the primary address that exporters
///     (Ansible, SSH, hosts) use.
/// </summary>
public interface IIpResource {
    List<string> Ips { get; set; }
}

public static class IpAddresses {
    public static string? Primary(this Resource resource) =>
        resource is IIpResource { Ips.Count: > 0 } r
            ? r.Ips.FirstOrDefault(ip => !string.IsNullOrWhiteSpace(ip))
            : null;

    public static string? IpList(this Resource resource) =>
        resource is IIpResource { Ips.Count: > 0 } r
            ? string.Join(", ", r.Ips.Where(ip => !string.IsNullOrWhiteSpace(ip)))
            : null;

    public static bool TryNormalize(string? value, out string normalized) {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var trimmed = value.Trim();

        // IPAddress.TryParse accepts "1" as 0.0.0.1; only dotted or colon forms are addresses.
        if (!trimmed.Contains('.') && !trimmed.Contains(':'))
            return false;

        if (!IPAddress.TryParse(trimmed, out IPAddress? address))
            return false;

        // IPAddress.TryParse also takes "10.0.0" and "10.1" as shorthand; an inventory
        // wants the full dotted quad.
        if (address.AddressFamily == AddressFamily.InterNetwork && trimmed.Split('.').Length != 4)
            return false;

        normalized = address.ToString();
        return true;
    }

    public static bool IsIpv4(string value) =>
        IPAddress.TryParse(value, out IPAddress? a) && a.AddressFamily == AddressFamily.InterNetwork;

    public static bool IsIpv6(string value) =>
        IPAddress.TryParse(value, out IPAddress? a) && a.AddressFamily == AddressFamily.InterNetworkV6;
}
