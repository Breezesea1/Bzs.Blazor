using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class EntryFileBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PickerPreservesReadableFilesAcrossInvalidSelectionRemovalAndRetry()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var input = Page.GetByLabel("Attachments", new() { Exact = false });
        var status = Page.GetByTestId("entry-file-status");
        var first = new FilePayload { Name = "agenda.txt", MimeType = "text/plain", Buffer = "notes"u8.ToArray() };
        var second = new FilePayload { Name = "recap.txt", MimeType = "text/plain", Buffer = "recap!"u8.ToArray() };
        var invalid = new FilePayload { Name = "image.png", MimeType = "image/png", Buffer = [1] };

        await input.FocusAsync();
        var chooser = await Page.RunAndWaitForFileChooserAsync(() => Page.Keyboard.PressAsync("Enter"));
        await chooser.SetFilesAsync([first, second]);
        await Expect(status).ToHaveTextAsync("Selected agenda.txt, recap.txt.");
        // The file module can populate the new native picker after the status renders.
        await Expect(input).Not.ToHaveValueAsync(string.Empty);
        var name = await input.GetAttributeAsync("name");
        Assert.False(string.IsNullOrWhiteSpace(name));

        await ExpectNativeFilesAsync(input, "agenda.txt", "recap.txt");
        await input.EvaluateAsync("picker => picker.value = ''");
        await input.DispatchEventAsync("cancel");
        await Expect(status).ToHaveTextAsync("Selected agenda.txt, recap.txt.");
        await ExpectNativeFilesAsync(input, "agenda.txt", "recap.txt");

        await input.SetInputFilesAsync([first, invalid]);
        await Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(input).ToHaveAccessibleDescriptionAsync("Plain text files (.txt) Choose files of a supported type.");
        await Expect(status).ToHaveTextAsync("Selected agenda.txt, recap.txt.");
        await Expect(Page.GetByRole(AriaRole.List, new() { Name = "Selected files" }).GetByRole(AriaRole.Listitem)).ToHaveCountAsync(2);
        await ExpectNativeFilesAsync(input, "agenda.txt", "recap.txt");

        var remove = Page.GetByRole(AriaRole.Button, new() { Name = "Remove: agenda.txt" });
        await remove.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Removed agenda.txt.");
        await ExpectNativeFilesAsync(input, "recap.txt");
        await Expect(input).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Check attachments" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Read 6 bytes from the accepted attachments.");

        await input.SetInputFilesAsync([first]);
        await Expect(status).ToHaveTextAsync("Selected agenda.txt.");
        await Expect(input).ToHaveAttributeAsync("name", name!);
        await Expect(Page.GetByRole(AriaRole.List, new() { Name = "Selected files" }).GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await ExpectNativeFilesAsync(input, "agenda.txt");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Clear files", Exact = true }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Selection cleared.");
        await ExpectNativeFilesAsync(input);
        await input.SetInputFilesAsync([invalid]);
        await Expect(input).ToHaveAccessibleDescriptionAsync("Plain text files (.txt) Choose files of a supported type.");
        await ExpectNativeFilesAsync(input);
        AssertNoUnexpectedBrowserErrors("picker validation and file lifetime");
    }

    [Fact]
    public async Task DropUsesTheSameFormFieldAndSelectionValidationAsThePicker()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var input = Page.GetByLabel("Attachments", new() { Exact = false });
        var status = Page.GetByTestId("entry-file-status");
        var name = await input.GetAttributeAsync("name");
        Assert.False(string.IsNullOrWhiteSpace(name));
        var zone = Page.GetByRole(AriaRole.Group, new() { Name = "File drop zone" });
        await Expect(zone).ToHaveAccessibleDescriptionAsync("Drop files here or use the file picker.");

        await DragAsync(zone, ["agenda.txt"], ["dragenter", "dragover"]);
        await Expect(zone).ToHaveCSSAsync("outline-style", "solid");
        await DragAsync(zone, ["agenda.txt"], ["dragleave"]);
        await Expect(zone).ToHaveCSSAsync("outline-style", "none");
        await Expect(status).ToHaveTextAsync(string.Empty);

        await DropAsync(input, "agenda.txt");
        await Expect(status).ToHaveTextAsync("Selected agenda.txt.", new() { Timeout = 4000 });
        await Expect(input).ToHaveAttributeAsync("name", name!);

        await DropAsync(input, "recap.txt", "image.png");
        await Expect(input).ToHaveAccessibleDescriptionAsync("Plain text files (.txt) Choose files of a supported type.");
        await Expect(status).ToHaveTextAsync("Selected agenda.txt.");

        var remove = Page.GetByRole(AriaRole.Button, new() { Name = "Remove: agenda.txt" });
        await remove.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Removed agenda.txt.");

        await DropAsync(input, "recap.txt");
        await Expect(status).ToHaveTextAsync("Selected recap.txt.");
        await Expect(input).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Page.GetByRole(AriaRole.List, new() { Name = "Selected files" }).GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Check attachments" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Read 5 bytes from the accepted attachments.");

        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Disable attachment picker" }).CheckAsync();
        await Expect(input).ToBeDisabledAsync();
        await ExpectNativeFilesAsync(input);
        await DragAsync(zone, ["agenda.txt"], ["dragenter", "dragover"]);
        await Expect(zone).ToHaveCSSAsync("outline-style", "none");
        await DropAsync(zone, "agenda.txt");
        await Expect(status).ToHaveTextAsync("Read 5 bytes from the accepted attachments.");
        await Expect(Page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = "recap.txt" })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("drop and picker parity");
    }

    [Fact]
    public async Task ADisabledFieldsetPreventsDragFeedbackAndFileChangesUntilReenabled()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var picker = Page.GetByLabel("Attachments", new() { Exact = false });
        var zone = Page.GetByRole(AriaRole.Group, new() { Name = "File drop zone" });
        var status = Page.GetByTestId("entry-file-status");
        await DropAsync(zone, "agenda.txt");
        await Expect(status).ToHaveTextAsync("Selected agenda.txt.");
        await zone.EvaluateAsync("""
            zone => {
                const form = zone.closest('form');
                const fieldset = document.createElement('fieldset');
                fieldset.disabled = true;
                form.before(fieldset);
                fieldset.append(form);
                window.fileChanges = 0;
                zone.addEventListener('change', () => window.fileChanges++);
            }
            """);
        await Expect(picker).ToBeDisabledAsync();
        await DragAsync(zone, ["recap.txt"], ["dragenter", "dragover"]);
        Assert.Equal("none", await zone.EvaluateAsync<string>("zone => getComputedStyle(zone).outlineStyle"));
        await DropAsync(zone, "recap.txt");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.fileChanges"));
        await Expect(status).ToHaveTextAsync("Selected agenda.txt.");
        await Expect(zone.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Expect(zone.GetByRole(AriaRole.Listitem)).ToContainTextAsync("agenda.txt");

        await zone.EvaluateAsync("zone => zone.closest('fieldset').disabled = false");
        await Expect(picker).ToBeEnabledAsync();
        await DropAsync(zone, "recap.txt");
        await Expect(status).ToHaveTextAsync("Selected recap.txt.");
        Assert.Equal(1, await Page.EvaluateAsync<int>("window.fileChanges"));
        AssertNoUnexpectedBrowserErrors("disabled fieldset and file drops");
    }

    private static async Task ExpectNativeFilesAsync(ILocator input, params string[] names)
    {
        var files = await input.EvaluateAsync<string[]>("""
            picker => new FormData(picker.form).getAll(picker.name)
                .filter(file => file instanceof File && file.name)
                .map(file => file.name)
            """);
        Assert.Equal(names, files);
    }

    internal static Task DropAsync(ILocator target, params string[] names) =>
        DragAsync(target, names, ["dragenter", "dragover", "drop"]);

    private static async Task DragAsync(ILocator target, string[] names, string[] events)
    {
        var zone = target.Locator("xpath=ancestor-or-self::*[@data-bzs-drop-zone][1]");
        await Assertions.Expect(zone).ToHaveAttributeAsync("data-bzs-drop-ready", "true");
        await target.EvaluateAsync("""
            (element, [names, events]) => {
                const transfer = new DataTransfer();
                for (const name of names) {
                    transfer.items.add(new File(['notes'], name, { type: name.endsWith('.txt') ? 'text/plain' : 'image/png' }));
                }
                for (const type of events) {
                    element.dispatchEvent(new DragEvent(type, { bubbles: true, cancelable: true, dataTransfer: transfer }));
                }
            }
            """, new[] { names, events });
    }

    private async Task OpenFormsAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
    }
}
