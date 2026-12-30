using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureWorkflowBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task InvalidSubmissionOpensTheCorrectionAndRetainsEarlierDraftsUntilApproval()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        var workflow = Page.GetByRole(AriaRole.Region, new() { Name = "Transfer approval" });
        var draft = workflow.GetByRole(AriaRole.Button, new() { NameRegex = new("^Draft(?: Completed)?$") });
        var delivery = workflow.GetByRole(AriaRole.Button, new() { Name = "Delivery", Exact = true });
        var draftNotes = workflow.GetByRole(AriaRole.Button, new() { Name = "Draft notes" });
        var schedule = workflow.GetByRole(AriaRole.Button, new() { Name = "Schedule" });
        var note = workflow.GetByRole(AriaRole.Textbox, new() { Name = "Transfer note" });
        var recipientSection = workflow.GetByRole(AriaRole.Button, new() { Name = "Recipient details" });
        var recipient = workflow.GetByRole(AriaRole.Textbox, new() { Name = "Recipient name" });
        var submit = workflow.GetByRole(AriaRole.Button, new() { Name = "Approve transfer" });

        await note.FillAsync("Hold at the north entrance");
        await note.PressAsync("Tab");
        await draftNotes.FocusAsync();
        await draftNotes.PressAsync("ArrowDown");
        await Expect(schedule).ToBeFocusedAsync();
        await schedule.PressAsync("Space");
        await Expect(schedule).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(draft).ToHaveAttributeAsync("aria-current", "step");
        await Expect(workflow.GetByRole(AriaRole.Status)).ToHaveCountAsync(0);

        await submit.ClickAsync();
        await Expect(delivery).ToHaveAttributeAsync("aria-current", "step");
        await Expect(recipientSection).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(recipient).ToBeFocusedAsync();
        await Expect(recipient).ToHaveAccessibleDescriptionAsync("Enter the recipient name.");
        await Expect(workflow.GetByRole(AriaRole.Status)).ToHaveCountAsync(0);

        await draft.ClickAsync();
        await draftNotes.ClickAsync();
        await Expect(note).ToHaveValueAsync("Hold at the north entrance");
        await workflow.GetByRole(AriaRole.Button, new() { Name = "Continue to delivery" }).ClickAsync();
        await Expect(draft).ToHaveAccessibleNameAsync("Draft Completed");
        await recipient.FillAsync("Lin Chen");
        await submit.ClickAsync();
        await Expect(workflow.GetByRole(AriaRole.Status)).ToHaveTextAsync("Transfer approved");
        await Expect(recipient).ToHaveValueAsync("Lin Chen");
    }
}
