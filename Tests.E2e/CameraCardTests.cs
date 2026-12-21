using Microsoft.Playwright;
using Tests.E2e.Infra;
using Tests.E2e.PageObjectModels;
using Xunit.Abstractions;

namespace Tests.E2e;

public class CameraCardTests(
    PlaywrightFixture fixture,
    ITestOutputHelper output) : E2ETestBase(fixture, output) {
    private readonly PlaywrightFixture _fixture = fixture;

    [Fact]
    public async Task User_Can_Add_Edit_And_Delete_Camera() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();
        var name = $"e2e-camera-{Guid.NewGuid():N}"[..16];

        try {
            await page.GotoAsync($"{_fixture.BaseUrl}/cameras/list");

            var list = new CameraListPom(page);
            await list.AddCameraAsync(name);

            if (!page.Url.Contains($"/resources/hardware/{name}",
                    StringComparison.OrdinalIgnoreCase))
                await list.OpenCameraAsync(name);

            var card = new CameraCardPom(page);
            await card.AssertVisibleAsync(name);

            await card.BeginEditAsync(name);
            await card.ModelInput(name).FillAsync("Reolink RLC-810A");
            await card.ResolutionInput(name).FillAsync("4K");
            await card.SaveAsync(name);

            await Assertions.Expect(card.ModelValue(name)).ToContainTextAsync("Reolink RLC-810A");
            await Assertions.Expect(card.ResolutionValue(name)).ToContainTextAsync("4K");

            await page.ReloadAsync();
            await Assertions.Expect(card.ModelValue(name)).ToContainTextAsync("Reolink RLC-810A");
            await Assertions.Expect(card.ResolutionValue(name)).ToContainTextAsync("4K");

            await card.DeleteAsync(name);
            await page.WaitForURLAsync("**/hardware/tree");
        }
        finally {
            await context.CloseAsync();
        }
    }

    [Fact]
    public async Task Hardware_page_links_to_the_cameras_list() {
        (IBrowserContext context, IPage page) = await CreatePageAsync();

        try {
            var hardware = new HardwareTreePom(page);
            await hardware.GotoAsync(_fixture.BaseUrl);

            await hardware.NavCameras.ClickAsync();

            await page.WaitForURLAsync("**/cameras/list");
        }
        finally {
            await context.CloseAsync();
        }
    }
}
