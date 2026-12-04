using Microsoft.Playwright;

namespace Tests.E2e.PageObjectModels;

public class IspListPom(IPage page) {
    public AddResourceComponent AddIsp => new(page, "isp");

    public ILocator PageRoot => page.GetByTestId("isp-page-root");
    public ILocator PageTitle => page.GetByTestId("isp-page-title");

    public ILocator Loading => page.GetByTestId("isp-loading");
    public ILocator EmptyState => page.GetByTestId("isp-empty");
    public ILocator IspList => page.GetByTestId("isp-list");

    public ILocator AddSection => page.GetByTestId("isp-add-section");

    // Must match AddResourceComponent test IDs
    public ILocator AddInput => page.GetByTestId("add-isp-input");
    public ILocator AddButton => page.GetByTestId("add-isp-button");

    // -------------------------------------------------
    // Dynamic Isp Items
    // -------------------------------------------------

    public ILocator IspItem(string name) => page.GetByTestId($"isp-item-{Sanitize(name)}");

    public ILocator OpenLink(string name) {
        return IspItem(name)
            .GetByTestId("open-isp-link");
    }

    public ILocator EditButton(string name) {
        return IspItem(name)
            .GetByTestId("edit-isp-button");
    }

    public ILocator SaveButton(string name) {
        return IspItem(name)
            .GetByTestId("save-isp-button");
    }

    public ILocator CancelButton(string name) {
        return IspItem(name)
            .GetByTestId("cancel-isp-button");
    }

    public ILocator RenameButton(string name) {
        return IspItem(name)
            .GetByTestId("rename-isp-button");
    }

    public ILocator CloneButton(string name) {
        return IspItem(name)
            .GetByTestId("clone-isp-button");
    }

    public ILocator DeleteButton(string name) {
        return IspItem(name)
            .GetByTestId("delete-isp-button");
    }

    // -------------------------------------------------
    // Navigation
    // -------------------------------------------------

    public async Task GotoAsync(string baseUrl) {
        await page.GotoAsync($"{baseUrl}/isp/list");
        await AssertLoadedAsync();
    }

    public async Task AssertLoadedAsync() {
        await Assertions.Expect(PageRoot).ToBeVisibleAsync();
        await Assertions.Expect(PageTitle).ToBeVisibleAsync();
    }

    public async Task WaitForListAsync() => await Assertions.Expect(IspList).ToBeVisibleAsync();

    // -------------------------------------------------
    // Actions
    // -------------------------------------------------

    public async Task AddIspAsync(string name) {
        await AddIsp.AddAsync(name);
        await Assertions.Expect(IspItem(name))
            .ToBeVisibleAsync();
    }

    public async Task DeleteIspAsync(string name) {
        await DeleteButton(name).ClickAsync();
        await page.GetByTestId("Isp-confirm-modal-confirm").ClickAsync();

        await Assertions.Expect(IspItem(name))
            .Not.ToBeVisibleAsync();
    }

    public async Task OpenIspAsync(string name) {
        await OpenLink(name).ClickAsync();
        await page.WaitForURLAsync($"**/resources/hardware/{name}");
    }

    public async Task AssertIspExists(string name) {
        await Assertions.Expect(IspItem(name))
            .ToBeVisibleAsync();
    }

    public async Task AssertIspDoesNotExist(string name) {
        await Assertions.Expect(IspItem(name))
            .Not.ToBeVisibleAsync();
    }

    private static string Sanitize(string value) => value.Replace(" ", "-");
}
