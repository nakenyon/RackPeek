using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class MainLayoutTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private readonly PlaywrightFixture _fixture = fixture;

    [Fact]
    public async Task Header_shows_the_brand_without_a_version_or_early_access_link() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();

        try {
            await page.GotoAsync(_fixture.BaseUrl);
            var layout = new MainLayoutPom(page);
            await layout.AssertLoadedAsync();

            await Assertions.Expect(layout.BrandText).ToHaveTextAsync("rackpeek");
            await Assertions.Expect(layout.MobileEarlyAccess).ToHaveCountAsync(0);
        }
        finally {
            await context.CloseAsync();
        }
    }
}
