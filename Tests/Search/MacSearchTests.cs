using RackPeek.Domain.Resources;
using RackPeek.Domain.Resources.Servers;
using RackPeek.Domain.Resources.SystemResources;
using RackPeek.Domain.Search;

namespace Tests.Search;

public class MacSearchTests {
    [Fact]
    public void A_device_can_be_found_by_part_of_its_mac_address() {
        var server = new Server { Name = "nas", Kind = Server.KindLabel, Macs = ["00:1a:2b:3c:4d:5e"] };
        var other = new Server { Name = "other", Kind = Server.KindLabel, Macs = ["aa:bb:cc:dd:ee:ff"] };

        IReadOnlyList<SearchResult> results = GlobalSearchService.Search(
            new List<Resource> { server, other }, "3c:4d");

        SearchResult hit = Assert.Single(results);
        Assert.Equal("nas", hit.Name);
        Assert.Equal("mac", hit.MatchedField);
    }

    [Fact]
    public void A_system_can_be_found_by_mac_address_in_capitals() {
        var vm = new SystemResource { Name = "vm1", Kind = SystemResource.KindLabel, Macs = ["52:54:00:11:22:33"] };

        IReadOnlyList<SearchResult> results = GlobalSearchService.Search(
            new List<Resource> { vm }, "52:54:00:11:22:33".ToUpperInvariant());

        Assert.Single(results);
    }
}
