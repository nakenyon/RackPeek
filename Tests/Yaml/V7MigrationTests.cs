using Tests.EndToEnd.Infra;
using Xunit.Abstractions;

namespace Tests.Yaml;

[Collection("Process-wide static state")]
public class V7MigrationTests(TempYamlCliFixture fs, ITestOutputHelper outputHelper)
    : IClassFixture<TempYamlCliFixture> {
    [Fact]
    public async Task A_v6_file_is_stamped_v7_and_keeps_everything_it_had() {
        var configPath = Path.Combine(fs.Root, "config.yaml");
        await File.WriteAllTextAsync(configPath, """
            version: 6
            resources:
            - kind: Switch
              name: sw01
              ports:
              - type: rj45
                speed: 1
                count: 8
              ips:
              - 10.0.0.2
            - kind: AccessPoint
              name: ap01
              ports:
              - type: rj45
                speed: 1
                count: 1
            connections:
            - a:
                resource: sw01
                portGroup: 0
                portIndex: 1
              b:
                resource: ap01
                portGroup: 0
                portIndex: 0
              label: uplink
            """);

        var output = await YamlCliTestHost.RunAsync(["switches", "list"], fs.Root, outputHelper, "config.yaml");
        Assert.Contains("sw01", output);

        var yaml = await File.ReadAllTextAsync(configPath);
        Assert.StartsWith("version: 7\n", yaml);
        Assert.Contains("- 10.0.0.2", yaml);
        Assert.Contains("resource: ap01", yaml);
        Assert.Contains("label: uplink", yaml);
        Assert.DoesNotContain("poe", yaml);
    }
}
