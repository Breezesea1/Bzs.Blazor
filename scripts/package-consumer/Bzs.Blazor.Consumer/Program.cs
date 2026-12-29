using System.Globalization;
using Bzs.Blazor;
using Bzs.Blazor.Consumer.Components;
using Microsoft.AspNetCore.StaticFiles;

var culture = CultureInfo.GetCultureInfo("zh-Hans");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddBzsBlazor();
// Exercise repeated registration as shared startup code would.
builder.Services.AddBzsBlazor();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".dat"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypes,
});
app.Use(async (context, next) =>
{
    if (context.Request.Path.Value?.EndsWith(".styles.css", StringComparison.OrdinalIgnoreCase) == true)
    {
        // Match the demo host. WebKit resolves relative bundle preload links
        // against the document URL instead of the stylesheet on deep links.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.Remove("Link");
            return Task.CompletedTask;
        });
    }

    if (context.Request.Path.StartsWithSegments("/exports"))
    {
        var policy = "style-src 'self'";
        if (context.Request.Path.StartsWithSegments("/exports/typed"))
        {
            var nonce = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
            context.Items["ExportNonce"] = nonce;
            policy += $" 'nonce-{nonce}'";
        }
        context.Response.Headers.ContentSecurityPolicy = policy;
    }
    await next();
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Bzs.Blazor.Consumer.Client._Imports).Assembly);

app.Run();
