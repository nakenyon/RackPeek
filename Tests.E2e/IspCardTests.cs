using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class IspCardTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private readonly PlaywrightFixture _fixture = fixture;

    [Fact]
    public async Task User_Can_Add_Edit_And_Delete_Isp() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var name = $"e2e-isp-{Guid.NewGuid():N}"[..16];

        try {
            await page.GotoAsync($"{_fixture.BaseUrl}/isp/list");

            var list = new IspListPom(page);
            await list.AddIspAsync(name);

            if (!page.Url.Contains($"/resources/hardware/{name}",
                    StringComparison.OrdinalIgnoreCase))
                await list.OpenIspAsync(name);

            var card = new IspCardPom(page);
            await card.AssertVisibleAsync(name);

            await card.BeginEditAsync(name);
            await card.PlanInput(name).FillAsync("Fibre-900");
            await card.DownloadInput(name).FillAsync("900");
            await card.UploadInput(name).FillAsync("110");
            await card.SaveAsync(name);

            await Assertions.Expect(card.PlanValue(name)).ToContainTextAsync("Fibre-900");
            await Assertions.Expect(card.DownloadValue(name)).ToContainTextAsync("900");
            await Assertions.Expect(card.UploadValue(name)).ToContainTextAsync("110");

            await page.ReloadAsync();
            await Assertions.Expect(card.PlanValue(name)).ToContainTextAsync("Fibre-900");

            await card.DeleteAsync(name);
            await page.WaitForURLAsync("**/hardware/tree");
        }
        finally {
            await context.CloseAsync();
        }
    }
}
