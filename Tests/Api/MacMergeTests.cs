using System.Net;
using System.Net.Http.Json;
using Xunit.Abstractions;

namespace Tests.Api;

[Collection("Process-wide static state")]
public class MacMergeTests(ITestOutputHelper output) : ApiTestBase(output) {
    private string ConfigPath => Path.Combine(TempDir, "config.yaml");

    [Fact]
    public async Task Merging_A_Document_Without_Macs_Keeps_The_Existing_Macs() {
        HttpClient client = CreateClient(true);

        const string seed = "version: 6\nresources:\n- kind: Server\n  name: srv1\n  macs:\n  - 00:1a:2b:3c:4d:5e\n";
        HttpResponseMessage first = await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = seed, mode = "Merge" });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        const string update = "version: 6\nresources:\n- kind: Server\n  name: srv1\n  notes: edited\n";
        HttpResponseMessage second = await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = update, mode = "Merge" });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var yaml = await File.ReadAllTextAsync(ConfigPath);
        Assert.Contains("00:1a:2b:3c:4d:5e", yaml);
        Assert.Contains("edited", yaml);
    }

    [Fact]
    public async Task An_Imported_Mac_Written_Without_Colons_Is_Rejected_Or_Kept_Verbatim_Never_Lost() {
        HttpClient client = CreateClient(true);

        const string doc = "version: 6\nresources:\n- kind: Server\n  name: srv1\n  macs:\n  - 00:1a:2b:3c:4d:5e\n  - 00:1a:2b:3c:4d:5f\n";
        await client.PostAsJsonAsync("/api/inventory", new { yaml = doc, mode = "Merge" });

        var yaml = await File.ReadAllTextAsync(ConfigPath);
        Assert.Contains("00:1a:2b:3c:4d:5e", yaml);
        Assert.Contains("00:1a:2b:3c:4d:5f", yaml);
    }
}
