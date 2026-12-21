using Microsoft.Playwright;

namespace Tests.E2e.PageObjectModels;

/// <summary>
///     The "Power over Ethernet" section on a hardware details page.
/// </summary>
public class PoeSummaryPom(IPage page) {
    public ILocator Section => page.GetByTestId("poe-section");

    public ILocator PoweredBy(string sourceName)
        => page.GetByTestId($"poe-powered-by-{sourceName.Replace(" ", "-")}");

    public ILocator Powering => page.GetByTestId("poe-powering");

    public ILocator PoweringRow(string poweredName)
        => page.GetByTestId($"poe-powering-{poweredName.Replace(" ", "-")}");
}
