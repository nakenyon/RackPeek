using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class PortGroupNameTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private const string _apPorts = "accesspoint-ports";
    private const string _switchPorts = "switch-ports";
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
    public async Task A_named_uplink_is_shown_by_its_name_instead_of_a_number() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-pgn-sw-{Guid.NewGuid():N}"[..16];
        var apName = $"e2e-pgn-ap-{Guid.NewGuid():N}"[..16];

        try {
            await SeedAsync(page, Config(switchName, apName));
            await OpenAsync(page, apName);

            var ports = new PortsPom(page);
            await ports.AddPortGroupAsync(_apPorts, "rj45", "2.5", 1, name: "Uplink");
            await Assertions.Expect(ports.PortModal(_apPorts)).ToHaveCountAsync(0);

            await Assertions.Expect(ports.PortGroupName(_apPorts, 1)).ToContainTextAsync("Uplink");
            await Assertions.Expect(ports.PortGridLabel(_apPorts, 1, 0)).ToHaveTextAsync("Uplink");
            await Assertions.Expect(ports.PortGridLabel(_apPorts, 0, 0)).ToHaveTextAsync("1");

            await OpenAsync(page, switchName);
            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 1);
            ConnectionModalPom modal = ports.ConnectionModalFor(_switchPorts);
            await modal.CreateConnectionAsync(
                switchName, ConnectionModalPom.GroupLabel("rj45", "2.5", 8), ConnectionModalPom.PortLabel(2),
                apName, ConnectionModalPom.GroupLabel("rj45", "2.5", 1, name: "Uplink"), "Uplink");
            await modal.AssertClosedAsync();

            await page.ReloadAsync();
            await Assertions.Expect(ports.Port(_switchPorts, 0, 1)).ToHaveAttributeAsync("title", $"{apName} (Uplink)");

            await OpenAsync(page, apName);
            await ports.RenamePortGroupAsync(_apPorts, 1, "");
            await Assertions.Expect(ports.PortGroupName(_apPorts, 1)).ToHaveCountAsync(0);
            await Assertions.Expect(ports.PortGridLabel(_apPorts, 1, 0)).ToHaveTextAsync("1");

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
