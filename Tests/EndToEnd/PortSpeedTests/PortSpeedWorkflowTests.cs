using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.PortSpeedTests;

[Collection("Process-wide static state")]
public class PortSpeedWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    private async Task<(string Output, string Yaml)> ExecuteAsync(params string[] args) {
        var output = await YamlCliTestHost.RunAsync(args, fs.Root, outputHelper, "config.yaml");
        outputHelper.WriteLine(output);
        return (output, await File.ReadAllTextAsync(Path.Combine(fs.Root, "config.yaml")));
    }

    private Task ResetAsync() => File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");

    [Theory]
    [InlineData("100M", "0.1")]
    [InlineData("100mbps", "0.1")]
    [InlineData("100 Mbps", "0.1")]
    [InlineData("10M", "0.01")]
    [InlineData("1000M", "1")]
    [InlineData("2.5G", "2.5")]
    [InlineData("0.1", "0.1")]
    [InlineData("1", "1")]
    public async Task Speed_can_be_typed_with_a_unit_and_is_kept_in_gbps(string typed, string stored) {
        await ResetAsync();
        await ExecuteAsync("other", "add", "printer01");

        (_, var yaml) = await ExecuteAsync(
            "other", "port", "add", "printer01", "--type", "rj45", "--speed", typed, "--count", "1");

        Assert.Contains($"speed: {stored}\n", yaml);
    }

    [Theory]
    [InlineData("fast")]
    [InlineData("100K")]
    [InlineData("M")]
    public async Task A_speed_that_cannot_be_read_is_refused(string typed) {
        await ResetAsync();
        await ExecuteAsync("other", "add", "printer01");

        (var output, var yaml) = await ExecuteAsync(
            "other", "port", "add", "printer01", "--type", "rj45", "--speed", typed, "--count", "1");

        Assert.Contains($"Port speed '{typed}' is not valid.", output);
        Assert.DoesNotContain("ports:", yaml);
    }

    [Fact]
    public async Task Fast_ethernet_ports_are_reported_in_megabits() {
        await ResetAsync();
        await ExecuteAsync("switches", "add", "sw01");
        await ExecuteAsync("switches", "port", "add", "sw01", "--type", "rj45", "--speed", "100M", "--count", "8");

        (var output, _) = await ExecuteAsync("switches", "summary");

        Assert.Contains("8×100M", output);
        Assert.DoesNotContain("0.1G", output);
    }

    [Fact]
    public async Task Desktop_and_server_nics_accept_fractional_speeds() {
        await ResetAsync();
        await ExecuteAsync("desktops", "add", "pc01");
        await ExecuteAsync("desktops", "nic", "add", "pc01", "--type", "rj45", "--speed", "1", "--ports", "1");

        (_, var yaml) = await ExecuteAsync(
            "desktops", "nic", "set", "pc01", "0", "--type", "rj45", "--speed", "2.5G", "--ports", "1");
        Assert.Contains("speed: 2.5\n", yaml);

        await ExecuteAsync("servers", "add", "srv01");
        (_, yaml) = await ExecuteAsync(
            "servers", "nic", "add", "srv01", "--type", "rj45", "--speed", "100M", "--ports", "1");
        Assert.Contains("speed: 0.1\n", yaml);
    }
}
