using Microsoft.Playwright;

namespace Tests.E2e.PageObjectModels;

public class CameraListPom(IPage page) {
    public AddResourceComponent AddCamera => new(page, "camera");

    public ILocator PageRoot => page.GetByTestId("camera-page-root");
    public ILocator PageTitle => page.GetByTestId("camera-page-title");

    public ILocator Loading => page.GetByTestId("camera-loading");
    public ILocator EmptyState => page.GetByTestId("camera-empty");
    public ILocator CameraList => page.GetByTestId("camera-list");

    public ILocator AddSection => page.GetByTestId("camera-add-section");

    // Must match AddResourceComponent test IDs
    public ILocator AddInput => page.GetByTestId("add-camera-input");
    public ILocator AddButton => page.GetByTestId("add-camera-button");

    // -------------------------------------------------
    // Dynamic Camera Items
    // -------------------------------------------------

    public ILocator CameraItem(string name) => page.GetByTestId($"camera-item-{Sanitize(name)}");

    public ILocator OpenLink(string name) {
        return CameraItem(name)
            .GetByTestId("open-camera-link");
    }

    public ILocator EditButton(string name) {
        return CameraItem(name)
            .GetByTestId("edit-camera-button");
    }

    public ILocator SaveButton(string name) {
        return CameraItem(name)
            .GetByTestId("save-camera-button");
    }

    public ILocator CancelButton(string name) {
        return CameraItem(name)
            .GetByTestId("cancel-camera-button");
    }

    public ILocator RenameButton(string name) {
        return CameraItem(name)
            .GetByTestId("rename-camera-button");
    }

    public ILocator CloneButton(string name) {
        return CameraItem(name)
            .GetByTestId("clone-camera-button");
    }

    public ILocator DeleteButton(string name) {
        return CameraItem(name)
            .GetByTestId("delete-camera-button");
    }

    // -------------------------------------------------
    // Navigation
    // -------------------------------------------------

    public async Task GotoAsync(string baseUrl) {
        await page.GotoAsync($"{baseUrl}/cameras/list");
        await AssertLoadedAsync();
    }

    public async Task AssertLoadedAsync() {
        await Assertions.Expect(PageRoot).ToBeVisibleAsync();
        await Assertions.Expect(PageTitle).ToBeVisibleAsync();
    }

    public async Task WaitForListAsync() => await Assertions.Expect(CameraList).ToBeVisibleAsync();

    // -------------------------------------------------
    // Actions
    // -------------------------------------------------

    public async Task AddCameraAsync(string name) {
        await AddCamera.AddAsync(name);
        await Assertions.Expect(CameraItem(name))
            .ToBeVisibleAsync();
    }

    public async Task DeleteCameraAsync(string name) {
        await DeleteButton(name).ClickAsync();
        await page.GetByTestId("Camera-confirm-modal-confirm").ClickAsync();

        await Assertions.Expect(CameraItem(name))
            .Not.ToBeVisibleAsync();
    }

    public async Task OpenCameraAsync(string name) {
        await OpenLink(name).ClickAsync();
        await page.WaitForURLAsync($"**/resources/hardware/{name}");
    }

    public async Task AssertCameraExists(string name) {
        await Assertions.Expect(CameraItem(name))
            .ToBeVisibleAsync();
    }

    public async Task AssertCameraDoesNotExist(string name) {
        await Assertions.Expect(CameraItem(name))
            .Not.ToBeVisibleAsync();
    }

    private static string Sanitize(string value) => value.Replace(" ", "-");
}
