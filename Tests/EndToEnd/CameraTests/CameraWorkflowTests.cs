using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.Cameras;
using RackPeek.Domain.Resources.SystemResources;
using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.CameraTests;

[Collection("Process-wide static state")]
public class CameraWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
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
    public async Task camera_cli_workflow_test() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");

        (var output, var yaml) = await ExecuteAsync("cameras", "add", "cam01");
        Assert.Equal("Camera 'cam01' added.\n", output);
        Assert.Contains("name: cam01", yaml);

        (output, yaml) = await ExecuteAsync(
            "cameras", "set", "cam01",
            "--model", "Reolink RLC-810A",
            "--resolution", "4K");
        Assert.Equal("Camera 'cam01' updated.\n", output);

        (output, yaml) = await ExecuteAsync("cameras", "ip", "add", "cam01", "192.168.30.21");
        Assert.Contains("192.168.30.21", output);

        (output, yaml) = await ExecuteAsync(
            "cameras", "port", "add", "cam01",
            "--type", "rj45", "--speed", "0.1", "--count", "1");
        Assert.Contains("cam01", output);

        Assert.Equal("""
                     version: 7
                     resources:
                     - kind: Camera
                       model: Reolink RLC-810A
                       resolution: 4K
                       ports:
                       - type: rj45
                         speed: 0.1
                         count: 1
                       ips:
                       - 192.168.30.21
                       name: cam01
                     connections: []

                     """, yaml);

        (output, yaml) = await ExecuteAsync("cameras", "get", "cam01");
        Assert.Equal("cam01  Model: Reolink RLC-810A, Resolution: 4K\n", output);

        (output, yaml) = await ExecuteAsync("cameras", "list");
        Assert.Contains("cam01", output);
        Assert.Contains("192.168.30.21", output);

        (output, yaml) = await ExecuteAsync("cameras", "describe", "cam01");
        Assert.Contains("Reolink RLC-810A", output);
        Assert.Contains("rj45", output);

        (output, yaml) = await ExecuteAsync("cameras", "rename", "cam01", "cam-driveway");
        Assert.Contains("cam-driveway", yaml);
        Assert.DoesNotContain("name: cam01", yaml);

        (output, yaml) = await ExecuteAsync("cameras", "del", "cam-driveway");
        Assert.DoesNotContain("cam-driveway", yaml);
    }

    [Fact]
    public async Task camera_alias_reaches_the_same_commands() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");

        (var output, var yaml) = await ExecuteAsync("camera", "add", "cam02");

        Assert.Equal("Camera 'cam02' added.\n", output);
        Assert.Contains("kind: Camera", yaml);
    }

    [Fact]
    public async Task camera_port_can_be_connected_to_a_switch_port() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("cameras", "add", "cam03");
        await ExecuteAsync("cameras", "port", "add", "cam03", "--type", "rj45", "--speed", "0.1", "--count", "1");
        await ExecuteAsync("switches", "add", "sw01");
        await ExecuteAsync("switches", "port", "add", "sw01", "--type", "rj45", "--speed", "1", "--count", "8");

        (var output, var yaml) = await ExecuteAsync("connections", "add", "sw01", "0", "3", "cam03", "0", "0");

        Assert.Contains("sw01:0:3 <-> cam03:0:0", output);
        Assert.Contains("resource: cam03", yaml);
    }

    [Fact]
    public async Task getting_a_missing_camera_reports_not_found() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");

        (var output, _) = await ExecuteAsync("cameras", "get", "does-not-exist");

        Assert.Contains("not found", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void a_system_cannot_run_on_a_camera() {
        var camera = new Camera { Name = "cam", Kind = Camera.KindLabel };

        Assert.False(Resource.CanRunOn<SystemResource>(camera));
    }
}
