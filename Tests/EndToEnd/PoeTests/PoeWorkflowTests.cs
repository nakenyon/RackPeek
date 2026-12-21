using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.PoeTests;

[Collection("Process-wide static state")]
public class PoeWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    private async Task<(string Output, int ExitCode, string Yaml)> ExecuteAsync(params string[] args) {
        outputHelper.WriteLine($"rpk {string.Join(" ", args)}");

        var exitCode = 0;
        var output = await YamlCliTestHost.RunAsync(args, fs.Root, outputHelper, "config.yaml", code => exitCode = code);
        outputHelper.WriteLine(output);

        return (output, exitCode, await File.ReadAllTextAsync(Path.Combine(fs.Root, "config.yaml")));
    }

    private async Task GivenPoeSwitchAndAccessPoint() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw01");
        await ExecuteAsync("switches", "port", "add", "sw01", "--type", "rj45", "--speed", "1", "--count", "8", "--poe", "poe+");
        await ExecuteAsync("other", "add", "ap01");
        await ExecuteAsync("other", "port", "add", "ap01", "--type", "rj45", "--speed", "1", "--count", "1");
    }

    [Fact]
    public async Task A_port_group_records_its_poe_class() {
        await GivenPoeSwitchAndAccessPoint();

        (_, _, var yaml) = await ExecuteAsync("switches", "describe", "sw01");

        Assert.Contains("""
                          ports:
                          - type: rj45
                            speed: 1
                            count: 8
                            poe: poe+
                        """, yaml);
    }

    [Fact]
    public async Task A_poe_connection_records_the_supplying_end_and_shows_in_poe_list() {
        await GivenPoeSwitchAndAccessPoint();

        (var output, var exitCode, var yaml) = await ExecuteAsync("connections", "add", "ap01", "0", "0", "sw01", "0", "3", "--poe");

        Assert.Equal(0, exitCode);
        Assert.Equal("Connection created: ap01:0:0 <-> sw01:0:3 (PoE)\n", output);
        Assert.Contains("poeFrom: b", yaml);

        (output, _, _) = await ExecuteAsync("poe", "list");
        Assert.Contains("sw01", output);
        Assert.Contains("port 4", output);
        Assert.Contains("PoE+", output);
        Assert.Contains("ap01", output);
        Assert.Contains("port 1", output);
        Assert.DoesNotContain("group", output);
    }

    [Fact]
    public async Task Poe_list_names_the_port_group_when_the_device_has_more_than_one() {
        await GivenPoeSwitchAndAccessPoint();
        await ExecuteAsync("switches", "port", "add", "sw01", "--type", "rj45", "--speed", "2.5", "--count", "4", "--poe", "poe++");
        await ExecuteAsync("connections", "add", "sw01", "1", "1", "ap01", "0", "0", "--poe");

        (var output, _, _) = await ExecuteAsync("poe", "list");

        Assert.Contains("port 2 (group 2)", output);
        Assert.Contains("PoE++", output);
    }

    [Fact]
    public async Task A_device_on_a_poe_port_is_not_powered_unless_the_cable_is_marked() {
        await GivenPoeSwitchAndAccessPoint();

        (_, var exitCode, var yaml) = await ExecuteAsync("connections", "add", "sw01", "0", "1", "ap01", "0", "0");

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("poeFrom", yaml);

        (var output, _, _) = await ExecuteAsync("poe", "list", "ap01");
        Assert.Equal("No PoE links found for 'ap01'.\n", output);
    }

    [Fact]
    public async Task Poe_is_refused_when_neither_end_can_supply_it() {
        await GivenPoeSwitchAndAccessPoint();
        await ExecuteAsync("other", "add", "pc01");
        await ExecuteAsync("other", "port", "add", "pc01", "--type", "rj45", "--speed", "1", "--count", "1");

        (var output, var exitCode, var yaml) = await ExecuteAsync("connections", "add", "pc01", "0", "0", "ap01", "0", "0", "--poe");

        Assert.Equal(2, exitCode);
        Assert.Contains("Neither end is on a PoE-capable port group", output);
        Assert.DoesNotContain("resource: pc01", yaml);
    }

    [Fact]
    public async Task Between_two_poe_ports_the_supplying_end_must_be_named() {
        await GivenPoeSwitchAndAccessPoint();
        await ExecuteAsync("switches", "add", "sw02");
        await ExecuteAsync("switches", "port", "add", "sw02", "--type", "rj45", "--speed", "1", "--count", "8", "--poe", "poe++");

        (var output, var exitCode, _) = await ExecuteAsync("connections", "add", "sw01", "0", "7", "sw02", "0", "0", "--poe");
        Assert.Equal(2, exitCode);
        Assert.Contains("Both ends are on PoE-capable port groups", output);

        (_, exitCode, var yaml) = await ExecuteAsync("connections", "add", "sw01", "0", "7", "sw02", "0", "0", "--poe-from", "b");
        Assert.Equal(0, exitCode);
        Assert.Contains("poeFrom: b", yaml);

        (output, _, _) = await ExecuteAsync("poe", "list", "sw01");
        Assert.Contains("PoE++", output);
    }

    [Fact]
    public async Task Naming_a_supplying_end_that_has_no_poe_is_refused() {
        await GivenPoeSwitchAndAccessPoint();

        (var output, var exitCode, _) = await ExecuteAsync("connections", "add", "sw01", "0", "2", "ap01", "0", "0", "--poe-from", "b");

        Assert.Equal(2, exitCode);
        Assert.Contains("End b is not on a PoE-capable port group", output);
    }

    [Fact]
    public async Task Removing_poe_from_a_group_turns_its_cables_back_into_data_only() {
        await GivenPoeSwitchAndAccessPoint();
        await ExecuteAsync("connections", "add", "sw01", "0", "4", "ap01", "0", "0", "--poe");

        (_, var exitCode, var yaml) = await ExecuteAsync("switches", "port", "set", "sw01", "--index", "0",
            "--type", "rj45", "--speed", "1", "--count", "8", "--poe", "none");

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("poeFrom", yaml);
        Assert.DoesNotContain("poe: poe+", yaml);
        Assert.Contains("resource: ap01", yaml);
    }

    [Fact]
    public async Task Setting_a_port_group_without_poe_keeps_its_class() {
        await GivenPoeSwitchAndAccessPoint();

        (_, _, var yaml) = await ExecuteAsync("switches", "port", "set", "sw01", "--index", "0",
            "--type", "rj45", "--speed", "2.5", "--count", "8");

        Assert.Contains("speed: 2.5", yaml);
        Assert.Contains("poe: poe+", yaml);
    }

    [Theory]
    [InlineData("802.3at", "poe+")]
    [InlineData("PoE++", "poe++")]
    [InlineData("af", "poe")]
    [InlineData("passive", "passive")]
    public async Task Poe_classes_are_stored_in_one_spelling(string typed, string stored) {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw03");

        (_, _, var yaml) = await ExecuteAsync("switches", "port", "add", "sw03", "--type", "rj45", "--speed", "1", "--count", "4", "--poe", typed);

        Assert.Contains($"poe: {stored}\n", yaml);
    }

    [Fact]
    public async Task An_unknown_poe_class_is_refused() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw04");

        (var output, var exitCode, var yaml) = await ExecuteAsync("switches", "port", "add", "sw04", "--type", "rj45", "--speed", "1", "--count", "4", "--poe", "lots");

        Assert.Equal(2, exitCode);
        Assert.Contains("PoE class 'lots' is not valid", output);
        Assert.DoesNotContain("ports:", yaml);
    }

    [Fact]
    public async Task Poe_is_refused_on_non_rj45_ports() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw05");

        (var output, var exitCode, _) = await ExecuteAsync("switches", "port", "add", "sw05", "--type", "sfp+", "--speed", "10", "--count", "2", "--poe", "poe");

        Assert.Equal(2, exitCode);
        Assert.Contains("PoE is only supported on rj45 ports", output);
    }

    [Fact]
    public async Task Adding_a_poe_port_group_turns_on_the_switch_poe_feature() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw06");

        (_, _, var yaml) = await ExecuteAsync("switches", "port", "add", "sw06", "--type", "rj45", "--speed", "1", "--count", "8");
        Assert.DoesNotContain("poe: true", yaml);

        (_, _, yaml) = await ExecuteAsync("switches", "port", "add", "sw06", "--type", "rj45", "--speed", "1", "--count", "4", "--poe", "poe+");
        Assert.Contains("poe: true", yaml);
    }

    [Fact]
    public async Task Giving_an_existing_router_group_a_poe_class_turns_on_its_poe_feature() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("routers", "add", "rt01");
        await ExecuteAsync("routers", "port", "add", "rt01", "--type", "rj45", "--speed", "1", "--count", "4");

        (_, _, var yaml) = await ExecuteAsync("routers", "port", "set", "rt01", "--index", "0",
            "--type", "rj45", "--speed", "1", "--count", "4", "--poe", "poe");

        Assert.Contains("poe: true", yaml);
    }

    [Fact]
    public async Task Clearing_a_poe_class_leaves_the_switch_poe_feature_alone() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw07");
        await ExecuteAsync("switches", "port", "add", "sw07", "--type", "rj45", "--speed", "1", "--count", "4", "--poe", "poe");

        (_, _, var yaml) = await ExecuteAsync("switches", "port", "set", "sw07", "--index", "0",
            "--type", "rj45", "--speed", "1", "--count", "4", "--poe", "none");

        Assert.Contains("poe: true", yaml);
    }
}
