using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.MacTests;

[Collection("Process-wide static state")]
public class MacWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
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

    [Theory]
    [InlineData("00:1A:2B:3C:4D:5E")]
    [InlineData("00-1a-2b-3c-4d-5e")]
    [InlineData("001a.2b3c.4d5e")]
    [InlineData("001A2B3C4D5E")]
    public async Task mac_is_stored_in_canonical_form_whatever_the_input_format(string input) {
        var name = $"mac-fmt-{Guid.NewGuid():N}"[..14];
        await ExecuteAsync("servers", "add", name);

        (_, var yaml) = await ExecuteAsync("servers", "mac", "add", name, input);

        Assert.Contains("- 00:1a:2b:3c:4d:5e", yaml);
    }

    [Fact]
    public async Task mac_cli_workflow_test() {
        // Values no other test in this class uses, because they share one config file.
        await ExecuteAsync("servers", "add", "macsrv");

        (var output, var yaml) = await ExecuteAsync("servers", "mac", "add", "macsrv", "0A:0B:0C:0D:0E:01");
        Assert.Contains("added to 'macsrv'", output);

        await ExecuteAsync("servers", "mac", "add", "macsrv", "0a-0b-0c-0d-0e-02");

        // The same address in another spelling is a duplicate, not a second entry.
        (_, yaml) = await ExecuteAsync("servers", "mac", "add", "macsrv", "0A0B.0C0D.0E01");
        Assert.Equal(1, CountOccurrences(yaml, "0a:0b:0c:0d:0e:01"));

        (output, _) = await ExecuteAsync("servers", "mac", "list", "macsrv");
        Assert.Contains("0a:0b:0c:0d:0e:01", output);
        Assert.Contains("0a:0b:0c:0d:0e:02", output);

        (output, yaml) = await ExecuteAsync("servers", "mac", "remove", "macsrv", "0A:0B:0C:0D:0E:02");
        Assert.Contains("removed from 'macsrv'", output);
        Assert.DoesNotContain("0a:0b:0c:0d:0e:02", yaml);
        Assert.Contains("0a:0b:0c:0d:0e:01", yaml);
    }

    [Theory]
    [InlineData("not-a-mac")]
    [InlineData("00:1a:2b:3c:4d")]
    [InlineData("00:1a:2b:3c:4d:5e:6f")]
    [InlineData("00:1a:2b:3c:4d:zz")]
    [InlineData("00:1a-2b:3c-4d:5e")]
    public async Task an_invalid_mac_is_rejected_and_nothing_is_stored(string input) {
        var name = $"mac-bad-{Guid.NewGuid():N}"[..14];
        await ExecuteAsync("servers", "add", name);

        (var output, _) = await ExecuteAsync("servers", "mac", "add", name, input);
        Assert.Contains("is not a valid MAC address", output);

        (output, _) = await ExecuteAsync("servers", "mac", "list", name);
        Assert.Contains("has no MAC addresses", output);
    }

    [Fact]
    public async Task systems_can_have_macs_too() {
        await ExecuteAsync("systems", "add", "macvm");

        (_, var yaml) = await ExecuteAsync("systems", "mac", "add", "macvm", "52:54:00:11:22:33");

        Assert.Contains("52:54:00:11:22:33", yaml);
    }

    private static int CountOccurrences(string text, string value) =>
        text.Split(value).Length - 1;
}
