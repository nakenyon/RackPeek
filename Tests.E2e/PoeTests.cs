using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class PoeTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private const string _switchPorts = "switch-ports";
    private readonly PlaywrightFixture _fixture = fixture;

    private static string Config(string switchName, string cameraName, string? switchPoe, string? poeFrom) {
        var lines = new List<string> {
            "version: 7",
            "resources:",
            "  - kind: Switch",
            $"    name: {switchName}",
            "    ports:",
            "      - type: rj45",
            "        speed: 1",
            "        count: 8"
        };
        if (switchPoe is not null)
            lines.Add($"        poe: {switchPoe}");

        lines.AddRange([
            "  - kind: Camera",
            $"    name: {cameraName}",
            "    ports:",
            "      - type: rj45",
            "        speed: 0.1",
            "        count: 1"
        ]);

        if (poeFrom is null) {
            lines.Add("connections: []");
        }
        else {
            lines.AddRange([
                "connections:",
                "  - a:",
                $"      resource: {switchName}",
                "      portGroup: 0",
                "      portIndex: 2",
                "    b:",
                $"      resource: {cameraName}",
                "      portGroup: 0",
                "      portIndex: 0",
                $"    poeFrom: {poeFrom}"
            ]);
        }

        return string.Join("\n", lines) + "\n";
    }

    [Fact]
    public async Task User_marks_ports_poe_and_powers_a_camera_from_one() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-poe-sw-{Guid.NewGuid():N}"[..16];
        var cameraName = $"e2e-poe-cam-{Guid.NewGuid():N}"[..17];

        try {
            await SeedAsync(page, Config(switchName, cameraName, null, null));
            await OpenAsync(page, switchName);

            var ports = new PortsPom(page);
            await ports.SetPortGroupPoeAsync(_switchPorts, 0, "PoE+");
            await Assertions.Expect(ports.PoeBadge(_switchPorts, 0)).ToContainTextAsync("PoE+");
            await Assertions.Expect(new SwitchCardPom(page).PoeBadge(switchName)).ToBeVisibleAsync();

            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 2);
            ConnectionModalPom modal = ports.ConnectionModalFor(_switchPorts);
            await modal.CreateConnectionAsync(
                switchName, ConnectionModalPom.GroupLabel("rj45", "1", 8, "PoE+"), ConnectionModalPom.PortLabel(3),
                cameraName, ConnectionModalPom.GroupLabel("rj45", "100", 1, speedUnit: "Mbps"), ConnectionModalPom.PortLabel(1),
                deliversPoe: true);
            await modal.AssertClosedAsync();

            await page.ReloadAsync();
            var poe = new PoeSummaryPom(page);
            await Assertions.Expect(poe.PoweringRow(cameraName)).ToContainTextAsync("port 3 · PoE+");
            await Assertions.Expect(ports.PoeMarker(_switchPorts, 0, 2)).ToBeVisibleAsync();

            await OpenAsync(page, cameraName);
            await Assertions.Expect(poe.PoweredBy(switchName)).ToContainTextAsync($"Powered by {switchName}");

            await DeleteAsync(page, cameraName, switchName);
        }
        finally {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task A_camera_on_a_poe_port_is_not_powered_unless_the_cable_says_so() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-poe-sw-{Guid.NewGuid():N}"[..16];
        var cameraName = $"e2e-poe-cam-{Guid.NewGuid():N}"[..17];

        try {
            await SeedAsync(page, Config(switchName, cameraName, "poe+", null));
            await OpenAsync(page, switchName);

            var ports = new PortsPom(page);
            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 2);
            ConnectionModalPom modal = ports.ConnectionModalFor(_switchPorts);
            await modal.ResourceBSelect.SelectOptionAsync(new SelectOptionValue { Label = cameraName });
            await modal.GroupBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.GroupLabel("rj45", "100", 1, speedUnit: "Mbps") });
            await modal.PortBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.PortLabel(1) });

            await Assertions.Expect(modal.PoeCheckbox).ToBeVisibleAsync();
            await Assertions.Expect(modal.PoeCheckbox).Not.ToBeCheckedAsync();
            await modal.SubmitButton.ClickAsync();
            await modal.AssertClosedAsync();

            await OpenAsync(page, cameraName);
            await Assertions.Expect(page.GetByTestId("camera-item-" + cameraName)).ToBeVisibleAsync();
            await Assertions.Expect(new PoeSummaryPom(page).Section).ToHaveCountAsync(0);

            await DeleteAsync(page, cameraName, switchName);
        }
        finally {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task Unticking_delivers_poe_stops_powering_the_camera() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-poe-sw-{Guid.NewGuid():N}"[..16];
        var cameraName = $"e2e-poe-cam-{Guid.NewGuid():N}"[..17];

        try {
            await SeedAsync(page, Config(switchName, cameraName, "poe++", "a"));
            await OpenAsync(page, cameraName);
            var poe = new PoeSummaryPom(page);
            await Assertions.Expect(poe.PoweredBy(switchName)).ToContainTextAsync("PoE++");

            await OpenAsync(page, switchName);
            var ports = new PortsPom(page);
            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 2);
            ConnectionModalPom modal = ports.ConnectionModalFor(_switchPorts);
            await Assertions.Expect(modal.PoeCheckbox).ToBeCheckedAsync();
            await modal.PoeCheckbox.UncheckAsync();
            await modal.SubmitButton.ClickAsync();
            await modal.AssertClosedAsync();

            await OpenAsync(page, cameraName);
            await Assertions.Expect(page.GetByTestId("camera-item-" + cameraName)).ToBeVisibleAsync();
            await Assertions.Expect(poe.Section).ToHaveCountAsync(0);

            await DeleteAsync(page, cameraName, switchName);
        }
        finally {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task Only_the_ports_picked_for_poe_can_power_a_camera() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var switchName = $"e2e-poe-sw-{Guid.NewGuid():N}"[..16];
        var cameraName = $"e2e-poe-cam-{Guid.NewGuid():N}"[..17];

        try {
            await SeedAsync(page, Config(switchName, cameraName, null, null));
            await OpenAsync(page, switchName);

            var ports = new PortsPom(page);
            await ports.SetPortGroupPoeAsync(_switchPorts, 0, "PoE+", 3);
            await Assertions.Expect(ports.PoeBadge(_switchPorts, 0)).ToContainTextAsync("PoE+ · port 3");

            ConnectionModalPom modal = ports.ConnectionModalFor(_switchPorts);
            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 0);
            await modal.ResourceBSelect.SelectOptionAsync(new SelectOptionValue { Label = cameraName });
            await modal.GroupBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.GroupLabel("rj45", "100", 1, speedUnit: "Mbps") });
            await modal.PortBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.PortLabel(1) });
            await Assertions.Expect(modal.PoeCheckbox).ToHaveCountAsync(0);
            await modal.CancelAsync();
            await modal.AssertClosedAsync();

            await ports.OpenConnectionFromPortAsync(_switchPorts, 0, 2);
            await modal.ResourceBSelect.SelectOptionAsync(new SelectOptionValue { Label = cameraName });
            await modal.GroupBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.GroupLabel("rj45", "100", 1, speedUnit: "Mbps") });
            await modal.PortBSelect.SelectOptionAsync(new SelectOptionValue { Label = ConnectionModalPom.PortLabel(1) });
            await modal.PoeCheckbox.CheckAsync();
            await modal.SubmitButton.ClickAsync();
            await modal.AssertClosedAsync();

            await page.ReloadAsync();
            await Assertions.Expect(new PoeSummaryPom(page).PoweringRow(cameraName)).ToContainTextAsync("port 3 · PoE+");

            await DeleteAsync(page, cameraName, switchName);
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

    private async Task DeleteAsync(IPage page, string cameraName, string switchName) {
        await OpenAsync(page, cameraName);
        await new CameraCardPom(page).DeleteAsync(cameraName);
        await page.WaitForURLAsync("**/hardware/tree");

        await OpenAsync(page, switchName);
        var sw = new SwitchCardPom(page);
        await sw.DeleteButton(switchName).ClickAsync();
        await sw.DeleteConfirmConfirmButton().ClickAsync();
        await page.WaitForURLAsync("**/hardware/tree");
    }
}
