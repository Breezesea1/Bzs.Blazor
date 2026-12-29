using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class RangeConstraintTests
{
    [Fact]
    public async Task SliderRangeConstraintChangeCannotValidateAnUnacceptedDraft()
    {
        using var form = new Form<BzsRangeSlider, BzsSliderRange>(new(-5m, 110m));
        form.Render((nameof(BzsRangeSlider.Max), 100m));
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Cut.FindAll("input")[0].Change("20");
        Assert.Equal("20", form.Cut.FindAll("output")[0].TextContent);
        Assert.Empty(form.Proposals);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Render((nameof(BzsRangeSlider.Max), 105m));
        Assert.Equal("20", form.Cut.FindAll("output")[0].TextContent);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Render((nameof(BzsRangeSlider.Max), 120m));
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));
        Assert.Equal("-5", form.Cut.FindAll("output")[0].TextContent);
        Assert.Empty(form.Proposals);

        form.Cut.FindAll("input")[0].Change("25");
        Assert.Equal(new BzsSliderRange(25m, 110m), Assert.Single(form.Proposals));
        Assert.Equal("-5", form.Cut.FindAll("output")[0].TextContent);
        form.Cut.Find("form").Submit();
        Assert.Equal(0, form.ValidSubmissions);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Accepted = form.Proposals[0];
        form.Render((nameof(BzsRangeSlider.Max), 120m));
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);

        form.Render((nameof(BzsRangeSlider.Max), 105m));
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));
    }

    [Fact]
    public async Task DateRangeConstraintChangeCannotValidateAnUnacceptedDraft()
    {
        var start = new DateOnly(2024, 1, 20);
        var end = new DateOnly(2024, 3, 15);
        using var form = new Form<BzsDateRangeInput, BzsDateRange?>(new BzsDateRange(start, end));
        form.Render(
            (nameof(BzsDateRangeInput.Culture), CultureInfo.GetCultureInfo("en-US")),
            (nameof(BzsDateRangeInput.Min), new DateOnly(2024, 2, 1)),
            (nameof(BzsDateRangeInput.Max), new DateOnly(2024, 2, 29)));
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Cut.FindAll("input")[0].Change("2/5/2024");
        Assert.Equal("2/5/2024", form.Cut.FindAll("input")[0].GetAttribute("value"));
        Assert.Empty(form.Proposals);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Render((nameof(BzsDateRangeInput.Max), new DateOnly(2024, 3, 1)));
        Assert.Equal("2/5/2024", form.Cut.FindAll("input")[0].GetAttribute("value"));
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Render((nameof(BzsDateRangeInput.Max), new DateOnly(2024, 3, 31)));
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));
        Assert.Equal("1/20/2024", form.Cut.FindAll("input")[0].GetAttribute("value"));
        Assert.Empty(form.Proposals);

        form.Cut.FindAll("input")[0].Change("2/6/2024");
        Assert.Equal(new BzsDateRange(new DateOnly(2024, 2, 6), end), Assert.Single(form.Proposals));
        Assert.Equal("1/20/2024", form.Cut.FindAll("input")[0].GetAttribute("value"));
        form.Cut.Find("form").Submit();
        Assert.Equal(0, form.ValidSubmissions);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));

        form.Accepted = form.Proposals[0];
        form.Render();
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);

        form.Render((nameof(BzsDateRangeInput.Max), new DateOnly(2024, 3, 1)));
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);
        Assert.False(await form.Cut.InvokeAsync(form.EditContext.Validate));
    }

    [Fact]
    public async Task DisabledSliderClearsItsErrorFromTheForm()
    {
        using var form = new Form<BzsSlider, decimal>(110m);
        form.Render();
        await VerifyDisabledValidationAsync(form);
    }

    [Fact]
    public async Task DisabledRangeSliderClearsItsErrorFromTheForm()
    {
        using var form = new Form<BzsRangeSlider, BzsSliderRange>(new(-5m, 110m));
        form.Render();
        await VerifyDisabledValidationAsync(form);
    }

    [Fact]
    public async Task DisabledRequiredDateRangeClearsItsErrorFromTheForm()
    {
        using var form = new Form<BzsDateRangeInput, BzsDateRange?>(null);
        form.Render((nameof(BzsDateRangeInput.Required), true));
        await VerifyDisabledValidationAsync(form);
    }

    [Fact]
    public async Task DisabledRequiredDateTimeClearsItsErrorFromTheForm()
    {
        using var form = new Form<BzsDateTimeInput, DateTime?>(null);
        form.Render((nameof(BzsDateTimeInput.Required), true));
        await VerifyDisabledValidationAsync(form);
    }

    [Fact]
    public async Task DisabledTimeClearsItsErrorAndRetainsTheDraftForCorrection()
    {
        using var form = new Form<BzsTimeInput, TimeOnly?>(new TimeOnly(9, 15));
        form.Render((nameof(BzsTimeInput.Culture), CultureInfo.GetCultureInfo("en-US")));
        form.Cut.Find("input").Change("14:");
        await VerifyDisabledValidationAsync(form);
        Assert.Equal("14:", form.Cut.Find("input").GetAttribute("value"));
        Assert.Empty(form.Proposals);
    }

    [Fact]
    public async Task DisabledDateTimeClearsTheFormErrorFromItsTimeDraft()
    {
        using var form = new Form<BzsDateTimeInput, DateTime?>(new DateTime(2024, 2, 10, 9, 15, 0));
        form.Render((nameof(BzsDateTimeInput.Culture), CultureInfo.GetCultureInfo("en-US")));
        form.Cut.FindAll("input")[1].Change("14:");
        await VerifyDisabledValidationAsync(form);

        form.Cut.FindAll("input")[1].KeyDown("Escape");
        var expectedTime = new TimeOnly(9, 15).ToString("t", CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal(expectedTime, form.Cut.FindAll("input")[1].GetAttribute("value"));
        Assert.Empty(form.Proposals);
        form.Cut.Find("form").Submit();
        Assert.Equal(2, form.ValidSubmissions);
    }

    private static async Task VerifyDisabledValidationAsync<TControl, TValue>(Form<TControl, TValue> form)
        where TControl : BzsInputBase<TValue>
    {
        const string applicationError = "Application rejected this field.";
        form.Cut.Find("form").Submit();
        Assert.Equal(0, form.ValidSubmissions);
        Assert.Single(form.EditContext.GetValidationMessages(form.Field));

        var applicationMessages = new ValidationMessageStore(form.EditContext);
        applicationMessages.Add(form.Field, applicationError);
        form.Render((nameof(BzsInputBase<TValue>.Disabled), true));
        Assert.All(form.Cut.FindAll("input"), input => Assert.True(input.HasAttribute("disabled")));
        Assert.Equal(applicationError, Assert.Single(form.EditContext.GetValidationMessages(form.Field)));
        form.Cut.Find("form").Submit();
        Assert.Equal(0, form.ValidSubmissions);
        Assert.Equal(applicationError, Assert.Single(form.EditContext.GetValidationMessages(form.Field)));

        applicationMessages.Clear(form.Field);
        await form.Cut.InvokeAsync(form.EditContext.NotifyValidationStateChanged);
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);
        Assert.Empty(form.EditContext.GetValidationMessages(form.Field));
        Assert.Empty(form.Cut.FindAll("[aria-invalid=true]"));

        form.Render((nameof(BzsInputBase<TValue>.Disabled), false));
        form.Cut.Find("form").Submit();
        Assert.Equal(1, form.ValidSubmissions);
        Assert.Single(form.EditContext.GetValidationMessages(form.Field));
    }

    private sealed class Form<TControl, TValue> : IDisposable where TControl : BzsInputBase<TValue>
    {
        private readonly BunitContext _context = new();

        internal Form(TValue accepted)
        {
            Accepted = accepted;
            EditContext = new EditContext(this);
            _context.Services.AddBzsBlazor();
            _context.JSInterop.Mode = JSRuntimeMode.Loose;
        }

        internal TValue Accepted { get; set; }
        internal EditContext EditContext { get; }
        internal FieldIdentifier Field => new(this, nameof(Accepted));
        internal List<TValue> Proposals { get; } = [];
        internal int ValidSubmissions { get; private set; }
        internal IRenderedComponent<EditForm> Cut { get; private set; } = default!;

        internal void Render(params (string Name, object Value)[] parameters)
        {
            if (Cut is null)
            {
                Cut = _context.Render<EditForm>(builder => builder
                    .Add(component => component.EditContext, EditContext)
                    .Add(component => component.OnValidSubmit, _ => ValidSubmissions++)
                    .Add(component => component.ChildContent, Content(parameters)));
            }
            else
            {
                Cut.Render(builder => builder.Add(component => component.ChildContent, Content(parameters)));
            }
        }

        private RenderFragment<EditContext> Content((string Name, object Value)[] parameters) => _ => builder =>
        {
            builder.OpenComponent<TControl>(0);
            builder.AddComponentParameter(1, nameof(BzsInputBase<TValue>.Value), Accepted);
            builder.AddComponentParameter(2, nameof(BzsInputBase<TValue>.ValueExpression), (Expression<Func<TValue>>)(() => Accepted));
            builder.AddComponentParameter(3, nameof(BzsInputBase<TValue>.ValueChanged), EventCallback.Factory.Create<TValue>(this, Proposals.Add));
            builder.AddMultipleAttributes(4, parameters.Select(parameter => KeyValuePair.Create(parameter.Name, parameter.Value)));
            builder.CloseComponent();
        };

        public void Dispose() => _context.Dispose();
    }
}
