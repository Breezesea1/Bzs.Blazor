using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class StructureWorkflowTests
{
    [Fact]
    public void StepNavigationRequestsAChangeAndKeepingTheCurrentStepKeepsItsContentVisible()
    {
        using var context = new BunitContext();
        var requested = new List<string>();
        var steps = context.Render<BzsStepper>(parameters => parameters
            .Add(component => component.Steps, new BzsStep[] { new("draft", "Draft"), new("delivery", "Delivery") })
            .Add(component => component.CurrentId, "draft")
            .Add(component => component.CurrentIdChanged, (string id) => requested.Add(id))
            .Add(component => component.StepContent, step => builder => builder.AddContent(0, $"{step.Label} content")));

        var destination = steps.FindAll("button").Single(button => button.TextContent.Contains("Delivery", StringComparison.Ordinal));
        Assert.Equal("button", destination.GetAttribute("type"));
        destination.Click();
        Assert.Equal(["delivery"], requested);
        Assert.Contains("Draft", steps.Find("[aria-current='step']").TextContent);
        Assert.Contains("Delivery content", steps.Find("[hidden]").TextContent);
    }

    [Fact]
    public void AccordionRequestsExpansionWithoutRemovingCollapsedFormFields()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./_content/Bzs.Blazor/Components/Accordion/BzsAccordion.razor.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        IReadOnlyCollection<string> requested = [];
        var accordion = context.Render<BzsAccordion>(parameters => parameters
            .Add(component => component.Items, new BzsAccordionSection[] { new("contact", "Recipient") })
            .Add(component => component.ExpandedIdsChanged, (IReadOnlyCollection<string> ids) => requested = ids)
            .Add(component => component.SectionContent, _ => builder => builder.AddMarkupContent(0, "<input aria-label='Recipient'>")));

        var toggle = accordion.Find("button");
        Assert.Equal("button", toggle.GetAttribute("type"));
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.NotNull(accordion.Find("[hidden] input"));
        toggle.Click();
        Assert.Equal(["contact"], requested);
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        accordion.Render(parameters => parameters.Add(component => component.ExpandedIds, requested));
        Assert.Equal("true", accordion.Find("button").GetAttribute("aria-expanded"));
        Assert.Empty(accordion.FindAll("[hidden] input"));
    }
}
