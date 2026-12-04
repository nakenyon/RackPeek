using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.Isps;
using RackPeek.Domain.Resources.SystemResources;
using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.IspTests;

[Collection("Process-wide static state")]
public class IspWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    private async Task<(string, string)> ExecuteAsync(params string[] args) {
        outputHelper.WriteLine($"rpk {string.Join(" ", args)}");

        var output = await YamlCliTestHost.RunAsync(
            args,
            fs.Root,
            outputHelper,
            "config.yaml");

        outputHelper.WriteLine(output);

        var yaml = await File.ReadAllTextAsync(Path.Combine(fs.Root, "config.yaml"));
        return (output, yaml);
    }

    [Fact]
    public async Task isp_cli_workflow_test() {
        (var output, var yaml) = await ExecuteAsync("isp", "add", "isp01");
        Assert.Equal("ISP 'isp01' added.\n", output);
        Assert.Contains("name: isp01", yaml);

        (output, yaml) = await ExecuteAsync(
            "isp", "set", "isp01",
            "--plan", "Fibre-900",
            "--down", "900",
            "--up", "110");
        Assert.Equal("ISP 'isp01' updated.\n", output);

        (output, yaml) = await ExecuteAsync("isp", "ip", "add", "isp01", "203.0.113.10");
        Assert.Contains("203.0.113.10", output);

        (output, yaml) = await ExecuteAsync(
            "isp", "port", "add", "isp01",
            "--type", "rj45", "--speed", "1", "--count", "1");
        Assert.Contains("isp01", output);

        Assert.Equal("""
                     version: 6
                     resources:
                     - kind: Isp
                       plan: Fibre-900
                       downloadMbps: 900
                       uploadMbps: 110
                       ports:
                       - type: rj45
                         speed: 1
                         count: 1
                       ips:
                       - 203.0.113.10
                       name: isp01
                     connections: []

                     """, yaml);

        (output, yaml) = await ExecuteAsync("isp", "get", "isp01");
        Assert.Contains("Fibre-900", output);

        (output, yaml) = await ExecuteAsync("isp", "list");
        Assert.Contains("isp01", output);
        Assert.Contains("900", output);

        (output, yaml) = await ExecuteAsync("isp", "describe", "isp01");
        Assert.Contains("Fibre-900", output);
        Assert.Contains("rj45", output);

        (output, yaml) = await ExecuteAsync("isp", "rename", "isp01", "isp-main");
        Assert.Contains("isp-main", yaml);
        Assert.DoesNotContain("name: isp01", yaml);

        (output, yaml) = await ExecuteAsync("isp", "del", "isp-main");
        Assert.DoesNotContain("isp-main", yaml);
    }

    [Fact]
    public async Task isp_port_can_be_connected_to_a_router_port() {
        await ExecuteAsync("isp", "add", "wan1");
        await ExecuteAsync("isp", "port", "add", "wan1", "--type", "rj45", "--speed", "1", "--count", "1");
        await ExecuteAsync("routers", "add", "edge1");
        await ExecuteAsync("routers", "port", "add", "edge1", "--type", "rj45", "--speed", "1", "--count", "4");

        (var output, var yaml) = await ExecuteAsync("connections", "add", "wan1", "0", "0", "edge1", "0", "0");

        Assert.Contains("wan1:0:0 <-> edge1:0:0", output);
        Assert.Contains("resource: wan1", yaml);
        Assert.Contains("resource: edge1", yaml);
    }

    [Fact]
    public async Task getting_a_missing_isp_reports_not_found() {
        (var output, _) = await ExecuteAsync("isp", "get", "does-not-exist");

        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void a_system_cannot_run_on_an_isp() {
        var isp = new Isp { Name = "wan", Kind = Isp.KindLabel };

        Assert.False(Resource.CanRunOn<SystemResource>(isp));
    }
}
