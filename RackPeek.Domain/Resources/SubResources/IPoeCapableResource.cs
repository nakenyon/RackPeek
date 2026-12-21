namespace RackPeek.Domain.Resources.SubResources;

/// <summary>
///     Hardware with a device-level "PoE" feature flag. Giving one of its port groups a
///     PoE class turns the flag on, so the card's Features agree with its ports.
/// </summary>
public interface IPoeCapableResource {
    bool? Poe { get; set; }
}
