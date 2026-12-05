using System.Net;
using System.Net.Http.Json;
using Xunit.Abstractions;

namespace Tests.Api;

[Collection("Process-wide static state")]
public class ExternalConfigEditTests(ITestOutputHelper output) : ApiTestBase(output) {
    private string ConfigPath => Path.Combine(TempDir, "config.yaml");

    private static string SystemsYaml(params string[] names) =>
        "version: 6\nresources:\n"
        + string.Concat(names.Select(n => $"- kind: System\n  name: {n}\n"))
        + "connections: []\n";

    [Fact]
    public async Task A_Delete_Made_By_Another_Process_Survives_The_Next_Api_Write() {
        HttpClient client = CreateClient(true);

        HttpResponseMessage seed = await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("alpha", "beta"), mode = "Merge" });
        Assert.Equal(HttpStatusCode.OK, seed.StatusCode);

        // The CLI inside the container is a separate process with its own copy: it
        // deletes alpha and writes the file, and the running server knows nothing of it.
        await File.WriteAllTextAsync(ConfigPath, SystemsYaml("beta"));

        HttpResponseMessage merge = await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("gamma"), mode = "Merge" });
        Assert.Equal(HttpStatusCode.OK, merge.StatusCode);

        var yaml = await File.ReadAllTextAsync(ConfigPath);
        Assert.Contains("name: beta", yaml);
        Assert.Contains("name: gamma", yaml);
        Assert.DoesNotContain("name: alpha", yaml);
    }

    [Fact]
    public async Task An_Addition_Made_By_Another_Process_Survives_The_Next_Api_Write() {
        HttpClient client = CreateClient(true);

        await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("alpha"), mode = "Merge" });

        await File.WriteAllTextAsync(ConfigPath, SystemsYaml("alpha", "added-by-cli"));

        await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("gamma"), mode = "Merge" });

        var yaml = await File.ReadAllTextAsync(ConfigPath);
        Assert.Contains("name: added-by-cli", yaml);
        Assert.Contains("name: gamma", yaml);
    }

    [Fact]
    public async Task A_Config_Damaged_By_Another_Process_Is_Not_Overwritten() {
        HttpClient client = CreateClient(true);

        await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("alpha", "beta"), mode = "Merge" });

        await File.WriteAllTextAsync(ConfigPath, "{ this is : not [ valid yaml");

        HttpResponseMessage merge = await client.PostAsJsonAsync(
            "/api/inventory", new { yaml = SystemsYaml("gamma"), mode = "Merge" });

        Assert.False(merge.IsSuccessStatusCode);
        Assert.Equal("{ this is : not [ valid yaml", await File.ReadAllTextAsync(ConfigPath));
    }

    [Fact]
    public async Task Writes_Through_The_Api_Alone_Still_Work_Repeatedly() {
        HttpClient client = CreateClient(true);

        foreach (var name in new[] { "one", "two", "three" }) {
            HttpResponseMessage response = await client.PostAsJsonAsync(
                "/api/inventory", new { yaml = SystemsYaml(name), mode = "Merge" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var yaml = await File.ReadAllTextAsync(ConfigPath);
        Assert.Contains("name: one", yaml);
        Assert.Contains("name: two", yaml);
        Assert.Contains("name: three", yaml);
    }
}
