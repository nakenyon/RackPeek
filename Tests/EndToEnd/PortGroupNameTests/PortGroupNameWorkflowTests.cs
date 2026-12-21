using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.PortGroupNameTests;

[Collection("Process-wide static state")]
public class PortGroupNameWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    private async Task<(string Output, int ExitCode, string Yaml)> ExecuteAsync(params string[] args) {
        outputHelper.WriteLine($"rpk {string.Join(" ", args)}");

        var exitCode = 0;
        var output = await YamlCliTestHost.RunAsync(args, fs.Root, outputHelper, "config.yaml", code => exitCode = code);
        outputHelper.WriteLine(output);

        return (output, exitCode, await File.ReadAllTextAsync(Path.Combine(fs.Root, "config.yaml")));
    }

    private async Task GivenSwitchAndInWallAccessPoint() {
        await File.WriteAllTextAsync(Path.Combine(fs.Root, "config.yaml"), "");
        await ExecuteAsync("switches", "add", "sw01");
        await ExecuteAsync("switches", "port", "add", "sw01", "--type", "rj45", "--speed", "2.5", "--count", "8", "--poe", "poe++");
        await ExecuteAsync("other", "add", "ap01");
        await ExecuteAsync("other", "port", "add", "ap01", "--name", "Uplink", "--type", "rj45", "--speed", "2.5", "--count", "1");
        await ExecuteAsync("other", "port", "add", "ap01", "--type", "rj45", "--speed", "1", "--count", "2");
    }

    [Fact]
    public async Task A_port_group_records_its_name() {
        await GivenSwitchAndInWallAccessPoint();

        (_, _, var yaml) = await ExecuteAsync("other", "describe", "ap01");

        Assert.Contains("""
                          ports:
                          - name: Uplink
                            type: rj45
                            speed: 2.5
                            count: 1
                          - type: rj45
                            speed: 1
                            count: 2
                        """, yaml);
    }

    [Fact]
    public async Task A_named_single_port_is_shown_by_its_name() {
        await GivenSwitchAndInWallAccessPoint();
        await ExecuteAsync("connections", "add", "sw01", "0", "1", "ap01", "0", "0", "--poe");

        (var output, _, _) = await ExecuteAsync("poe", "list");

        Assert.Contains("port 2", output);
        Assert.Contains("Uplink", output);
        Assert.DoesNotContain("group", output);
    }

    [Fact]
    public async Task Setting_a_port_group_without_a_name_keeps_it_and_an_empty_name_clears_it() {
        await GivenSwitchAndInWallAccessPoint();

        (_, _, var yaml) = await ExecuteAsync("other", "port", "set", "ap01", "--index", "0",
            "--type", "rj45", "--speed", "5", "--count", "1");

        Assert.Contains("name: Uplink", yaml);
        Assert.Contains("speed: 5", yaml);

        (_, var exitCode, yaml) = await ExecuteAsync("other", "port", "set", "ap01", "--index", "0",
            "--type", "rj45", "--speed", "5", "--count", "1", "--name", "");

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("name: Uplink", yaml);
    }

    [Fact]
    public async Task A_port_group_name_longer_than_32_characters_is_refused() {
        await GivenSwitchAndInWallAccessPoint();

        (var output, var exitCode, var yaml) = await ExecuteAsync("switches", "port", "add", "sw01",
            "--name", new string('x', 33), "--type", "sfp+", "--speed", "10", "--count", "2");

        Assert.Equal(2, exitCode);
        Assert.Contains("Port group name must be 32 characters or fewer", output);
        Assert.DoesNotContain("sfp+", yaml);
    }
}
