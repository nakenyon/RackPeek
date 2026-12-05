using Microsoft.Playwright;

namespace Tests.E2e.PageObjectModels;

public class MacsPom(IPage page) {
    private static string EditorId(string testIdPrefix) => $"{testIdPrefix}-resource-mac-editor";

    public ILocator Root(string testIdPrefix) => page.GetByTestId(EditorId(testIdPrefix));

    public ILocator AddButton(string testIdPrefix) =>
        Root(testIdPrefix).GetByTestId($"{EditorId(testIdPrefix)}-add");

    public ILocator Error(string testIdPrefix) =>
        Root(testIdPrefix).GetByTestId($"{EditorId(testIdPrefix)}-error");

    public ILocator Mac(string testIdPrefix, string mac) =>
        Root(testIdPrefix).GetByTestId($"{EditorId(testIdPrefix)}-mac-{mac}");

    public ILocator RemoveButton(string testIdPrefix, string mac) =>
        Root(testIdPrefix).GetByTestId($"{EditorId(testIdPrefix)}-mac-{mac}-remove");

    public ILocator ModalInput(string testIdPrefix) =>
        page.GetByTestId($"{EditorId(testIdPrefix)}-comma-separated-string-modal-input");

    public ILocator ModalSubmit(string testIdPrefix) =>
        page.GetByTestId($"{EditorId(testIdPrefix)}-comma-separated-string-modal-submit");

    public async Task AddAsync(string testIdPrefix, string value) {
        await AddButton(testIdPrefix).ClickAsync();
        await Assertions.Expect(ModalInput(testIdPrefix)).ToBeVisibleAsync();
        await ModalInput(testIdPrefix).FillAsync(value);
        await ModalSubmit(testIdPrefix).ClickAsync();
    }

    public async Task AssertVisibleAsync(string testIdPrefix, string mac) =>
        await Assertions.Expect(Mac(testIdPrefix, mac)).ToBeVisibleAsync();

    public async Task AssertNotVisibleAsync(string testIdPrefix, string mac) =>
        await Assertions.Expect(Mac(testIdPrefix, mac)).Not.ToBeVisibleAsync();

    public async Task RemoveAsync(string testIdPrefix, string mac) {
        await RemoveButton(testIdPrefix, mac).ClickAsync();
        await AssertNotVisibleAsync(testIdPrefix, mac);
    }
}
