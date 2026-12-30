using System.Globalization;
using Bunit;
using Bzs.Blazor.Site.Client.Components;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Tests;

public sealed class AppointmentFormTests
{
    [Fact]
    public void InvalidDraftRetainsTheAcceptedFieldsAndCorrectionAppendsOneResult()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var appointment = context.Render<AppointmentForm>();
            appointment.Find("#appointment-start").Change("3/12/2027");
            appointment.Find("#appointment-code").Input("ME-x");
            appointment.Find("form").Submit();

            Assert.Contains("Correct the highlighted fields", appointment.Find("[aria-label='Submission status']").TextContent);
            Assert.Equal("3/12/2027", appointment.Find("#appointment-start").GetAttribute("value"));
            Assert.Equal("2/20/2027", appointment.Find("#appointment-start-end").GetAttribute("value"));
            Assert.Equal("ME", appointment.Find("#appointment-code").GetAttribute("value"));
            var scheduled = new DateTime(2027, 2, 10, 14, 35, 0);
            Assert.Equal(scheduled.ToString("t", CultureInfo.CurrentCulture), appointment.Find("#appointment-when-time").GetAttribute("value"));
            Assert.Empty(appointment.FindAll("[aria-labelledby='appointment-result-title']"));

            appointment.Find("#appointment-start-end").Change("3/20/2027");
            appointment.Find("#appointment-code").Input("ME42");
            appointment.Find("form").Submit();
            appointment.Find("form").Submit();

            Assert.Contains("Accepted submissions: 1", appointment.Find("[aria-label='Submission status']").TextContent);
            var result = appointment.Find("[aria-labelledby='appointment-result-title']").TextContent;
            Assert.Contains(scheduled.ToString("g", CultureInfo.CurrentCulture), result);
            Assert.Contains("3/12/2027", result);
            Assert.Contains("3/20/2027", result);
            Assert.Contains("#1B5C79", result);
            Assert.Contains("3 of 5", result);
            Assert.Contains("ME-42", result);

            appointment.Find("#appointment-code").Input("XY");
            appointment.Find("form").Submit();
            Assert.Equal(result, appointment.Find("[aria-labelledby='appointment-result-title']").TextContent);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
