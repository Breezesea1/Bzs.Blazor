using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor.Tests;

public sealed class ColorDraftTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("#123")]
    public async Task DisabledPickerClearsItsErrorAndPreservesApplicationValidation(string? colour)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var model = new Appointment { Colour = colour };
        var editContext = new EditContext(model);
        var field = editContext.Field(nameof(Appointment.Colour));
        var applicationMessages = new ValidationMessageStore(editContext);
        var validSubmissions = 0;
        var invalidSubmissions = 0;

        RenderFragment<EditContext> Picker(bool disabled) => _ => builder =>
        {
            builder.OpenComponent<BzsColorPicker>(0);
            builder.AddComponentParameter(1, nameof(BzsColorPicker.Value), model.Colour);
            builder.AddComponentParameter(2, nameof(BzsColorPicker.ValueExpression), (Expression<Func<string?>>)(() => model.Colour));
            builder.AddComponentParameter(3, nameof(BzsColorPicker.Required), true);
            builder.AddComponentParameter(4, nameof(BzsColorPicker.Disabled), disabled);
            builder.CloseComponent();
        };

        var form = context.Render<EditForm>(parameters => parameters
            .Add(component => component.EditContext, editContext)
            .Add(component => component.OnValidSubmit, _ => validSubmissions++)
            .Add(component => component.OnInvalidSubmit, _ => invalidSubmissions++)
            .Add(component => component.ChildContent, Picker(disabled: false)));

        await form.Find("form").SubmitAsync();
        Assert.Equal(1, invalidSubmissions);

        const string applicationError = "This colour is reserved by the application.";
        await form.InvokeAsync(() => applicationMessages.Add(field, applicationError));
        form.Render(parameters => parameters.Add(component => component.ChildContent, Picker(disabled: true)));
        Assert.Equal(applicationError, Assert.Single(editContext.GetValidationMessages(field)));
        await form.Find("form").SubmitAsync();
        Assert.Equal(2, invalidSubmissions);
        Assert.Equal(applicationError, Assert.Single(editContext.GetValidationMessages(field)));

        await form.InvokeAsync(() => applicationMessages.Clear(field));
        await form.Find("form").SubmitAsync();
        Assert.Equal(1, validSubmissions);
        Assert.Empty(editContext.GetValidationMessages(field));

        form.Render(parameters => parameters.Add(component => component.ChildContent, Picker(disabled: false)));
        await form.Find("form").SubmitAsync();
        Assert.Equal(3, invalidSubmissions);
        Assert.Equal(1, validSubmissions);
        Assert.Single(editContext.GetValidationMessages(field));
    }

    private sealed class Appointment
    {
        public string? Colour { get; set; }
    }
}
