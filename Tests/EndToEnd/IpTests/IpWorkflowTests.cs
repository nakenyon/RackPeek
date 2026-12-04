using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.EndToEnd.IpTests;

[Collection("Process-wide static state")]
public class IpWorkflowTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    private string ConfigPath => Path.Combine(fs.Root, "config.yaml");

    private async Task<(string output, string yaml)> ExecuteAsync(params string[] args) {
        outputHelper.WriteLine($"rpk {string.Join(" ", args)}");

        var output = await YamlCliTestHost.RunAsync(args, fs.Root, outputHelper, "config.yaml");
        outputHelper.WriteLine(output);

        return (output, await File.ReadAllTextAsync(ConfigPath));
    }

    [Theory]
    [InlineData("servers", "add")]
    [InlineData("switches", "add")]
    [InlineData("routers", "add")]
    [InlineData("firewalls", "add")]
    [InlineData("accesspoints", "add")]
    [InlineData("desktops", "add")]
    [InlineData("laptops", "add")]
    [InlineData("ups", "add")]
    [InlineData("other", "add")]
    [InlineData("systems", "add")]
    public async Task every_addressable_kind_takes_ipv4_and_ipv6_addresses(string kind, string add) {
        await File.WriteAllTextAsync(ConfigPath, "");
        await ExecuteAsync(kind, add, "res01");

        (var output, var yaml) = await ExecuteAsync(kind, "ip", "add", "res01", "192.168.1.10");
        Assert.Equal("IP '192.168.1.10' added to 'res01'.\n", output);

        (_, yaml) = await ExecuteAsync(kind, "ip", "add", "res01", "2001:DB8::10");

        Assert.Contains("ips:\n  - 192.168.1.10\n  - 2001:db8::10\n", yaml.Replace("\r", ""));

        (output, _) = await ExecuteAsync(kind, "ip", "list", "res01");
        Assert.Equal("192.168.1.10 (primary)\n2001:db8::10\n", output);

        (output, yaml) = await ExecuteAsync(kind, "ip", "remove", "res01", "192.168.1.10");
        Assert.Equal("IP '192.168.1.10' removed from 'res01'.\n", output);
        Assert.DoesNotContain("192.168.1.10", yaml);
        Assert.Contains("2001:db8::10", yaml);
    }

    [Fact]
    public async Task adding_the_same_address_twice_keeps_one_and_primary_moves_it_first() {
        await File.WriteAllTextAsync(ConfigPath, "");
        await ExecuteAsync("switches", "add", "sw01");
        await ExecuteAsync("switches", "ip", "add", "sw01", "10.0.0.2");
        await ExecuteAsync("switches", "ip", "add", "sw01", "10.0.0.3");
        await ExecuteAsync("switches", "ip", "add", "sw01", "10.0.0.2");

        (_, var yaml) = await ExecuteAsync("switches", "ip", "add", "sw01", "10.0.0.3", "--primary");

        Assert.Contains("ips:\n  - 10.0.0.3\n  - 10.0.0.2\n", yaml.Replace("\r", ""));
    }

    [Theory]
    [InlineData("not-an-ip")]
    [InlineData("300.1.1.1")]
    [InlineData("10.0.0")]
    [InlineData("1")]
    [InlineData("12345::")]
    public async Task invalid_addresses_are_rejected_and_nothing_is_saved(string bad) {
        await File.WriteAllTextAsync(ConfigPath, "");
        await ExecuteAsync("routers", "add", "r01");

        (var output, var yaml) = await ExecuteAsync("routers", "ip", "add", "r01", bad);

        Assert.Contains("not a valid IPv4 or IPv6 address", output);
        Assert.DoesNotContain("ips:", yaml);
    }

    [Fact]
    public async Task system_set_replaces_the_whole_list_in_the_order_given() {
        await File.WriteAllTextAsync(ConfigPath, "");
        await ExecuteAsync("systems", "add", "sys01");
        await ExecuteAsync("systems", "ip", "add", "sys01", "10.9.9.9");

        (_, var yaml) = await ExecuteAsync("systems", "set", "sys01", "--ip", "10.0.20.10", "--ip", "fd00:20::10");

        Assert.Contains("ips:\n  - 10.0.20.10\n  - fd00:20::10\n", yaml.Replace("\r", ""));
        Assert.DoesNotContain("10.9.9.9", yaml);
    }

    [Fact]
    public async Task a_v5_system_ip_migrates_into_the_ips_list() {
        await File.WriteAllTextAsync(ConfigPath, """
                                                 version: 5
                                                 resources:
                                                 - kind: System
                                                   name: sys01
                                                   ip: 10.0.20.10
                                                 - kind: Service
                                                   name: web
                                                   network:
                                                     ip: 10.0.20.10
                                                     port: 80
                                                     protocol: TCP
                                                   endpoints:
                                                   - ip: 10.0.20.10
                                                     port: 80
                                                     protocol: TCP
                                                   runsOn:
                                                   - sys01
                                                 """);

        (_, var yaml) = await ExecuteAsync("systems", "ip", "add", "sys01", "fd00::5");

        yaml = yaml.Replace("\r", "");
        Assert.StartsWith("version: 6", yaml);
        Assert.Contains("ips:\n  - 10.0.20.10\n  - fd00::5\n", yaml);
        Assert.DoesNotContain("\n  ip: 10.0.20.10", yaml);
        Assert.Contains("network:\n    ip: 10.0.20.10", yaml);
    }

    [Fact]
    public async Task exporters_use_the_primary_address_of_any_hardware_or_system() {
        await File.WriteAllTextAsync(ConfigPath, "");
        await ExecuteAsync("routers", "add", "edge");
        await ExecuteAsync("routers", "ip", "add", "edge", "2001:db8::1");
        await ExecuteAsync("routers", "ip", "add", "edge", "192.168.1.1");
        await ExecuteAsync("routers", "ip", "add", "edge", "192.168.1.254", "--primary");

        (var hosts, _) = await ExecuteAsync("hosts", "export");

        Assert.Contains("192.168.1.254 edge", hosts);
        Assert.DoesNotContain("2001:db8::1", hosts);
    }
}
