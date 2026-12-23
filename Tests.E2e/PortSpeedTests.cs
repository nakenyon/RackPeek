using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class PortSpeedTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private const string _apPorts = "accesspoint-ports";
    private readonly PlaywrightFixture _fixture = fixture;

    private static string Config(string switchName, string apName) => $"""
        version: 7
        resources:
          - kind: Switch
            name: {switchName}
            ports:
              - type: rj45
                speed: 2.5
                count: 8
          - kind: AccessPoint
            name: {apName}
            ports:
              - type: rj45
                speed: 1
                count: 2
        connections: []

        """;

    [Fact]
    public async Task A_fast_ethernet_port_is_entered_and_shown_in_mbps() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-spd-sw-{Guid.NewGuid():N}"[..16];
        var apName = $"e2e-spd-ap-{Guid.NewGuid():N}"[..16];

        try {
            await SeedAsync(page, Config(switchName, apName));
            await OpenAsync(page, apName);

            var ports = new PortsPom(page);
            await ports.AddPortGroupAsync(_apPorts, "rj45", "100", 1, speedUnit: "Mbps");
            await Assertions.Expect(ports.PortModal(_apPorts)).ToHaveCountAsync(0);

            await page.ReloadAsync();
            await Assertions.Expect(ports.EditPortGroupButton(_apPorts, 0)).ToContainTextAsync("rj45 — 1 Gbps (2 ports)");
            await Assertions.Expect(ports.EditPortGroupButton(_apPorts, 1)).ToContainTextAsync("rj45 — 100 Mbps (1 ports)");

            await ports.EditPortGroupButton(_apPorts, 1).ClickAsync();
            await Assertions.Expect(ports.PortSpeedSelect(_apPorts)).ToHaveValueAsync("100");
            await Assertions.Expect(ports.PortSpeedUnit(_apPorts)).ToHaveValueAsync("Mbps");

            await ports.PortSpeedSelect(_apPorts).FillAsync("2.5");
            await ports.PortSpeedUnit(_apPorts).SelectOptionAsync("Gbps");
            await ports.PortSubmit(_apPorts).ClickAsync();
            await Assertions.Expect(ports.EditPortGroupButton(_apPorts, 1)).ToContainTextAsync("rj45 — 2.5 Gbps (1 ports)");

            await DeleteAsync(page, apName, switchName);
        }
        finally {
            await context.CloseAsync();
        }
    }

    private async Task SeedAsync(IPage page, string yaml) {
        var import = new YamlImportPom(page);
        await import.GotoAsync(_fixture.BaseUrl);
        await import.PasteAsync(yaml);
        await import.AssertNoErrorAsync();
        await import.ApplyAsync();
    }

    private async Task OpenAsync(IPage page, string name) =>
        await page.GotoAsync($"{_fixture.BaseUrl}/resources/hardware/{Uri.EscapeDataString(name)}");

    private async Task DeleteAsync(IPage page, string apName, string switchName) {
        await OpenAsync(page, apName);
        var ap = new AccessPointCardPom(page);
        await ap.DeleteButton(apName).ClickAsync();
        await ap.DeleteConfirmButton.ClickAsync();
        await page.WaitForURLAsync("**/hardware/tree");

        await OpenAsync(page, switchName);
        var sw = new SwitchCardPom(page);
        await sw.DeleteButton(switchName).ClickAsync();
        await sw.DeleteConfirmConfirmButton().ClickAsync();
        await page.WaitForURLAsync("**/hardware/tree");
    }
}
