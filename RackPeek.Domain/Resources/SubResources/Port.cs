namespace RackPeek.Domain.Resources.SubResources;

public class Port {
    /// <summary>
    ///     What the device itself calls these ports, such as <c>Uplink</c> or <c>WAN</c>.
    ///     A named group of one port is shown by its name instead of a number.
    /// </summary>
    public string? Name { get; set; }

    public string? Type { get; set; }
    public double? Speed { get; set; }
    public int? Count { get; set; }

    /// <summary>
    ///     The PoE class these ports can supply (see <see cref="PoeClass" />). Capability
    ///     only: whether a cable actually carries power is <c>Connection.PoeFrom</c>.
    /// </summary>
    public string? Poe { get; set; }

    /// <summary>
    ///     The ports in this group that supply <see cref="Poe" />, as port numbers counted
    ///     from 1. Absent means every port does.
    /// </summary>
    public List<int>? PoePorts { get; set; }
}
