using Bzs.Blazor;
using Bzs.Blazor.Site.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddBzsBlazor();
builder.Services.AddDemoCatalog();

var host = builder.Build();
DemoCulture.ApplyCurrentCulture(new Uri(host.Services.GetRequiredService<NavigationManager>().Uri));

await host.RunAsync();
