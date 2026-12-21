namespace RackPeek.Domain.Resources.SubResources;

public class Port {
    public string? Type { get; set; }
    public double? Speed { get; set; }
    public int? Count { get; set; }

    /// <summary>
    ///     The PoE class these ports can supply (see <see cref="PoeClass" />). Capability
    ///     only: whether a cable actually carries power is <c>Connection.PoeFrom</c>.
    /// </summary>
    public string? Poe { get; set; }
}
