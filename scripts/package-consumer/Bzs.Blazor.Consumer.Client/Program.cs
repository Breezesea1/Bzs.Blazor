using Bzs.Blazor;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddBzsBlazor();
// Exercise repeated registration as shared startup code would.
builder.Services.AddBzsBlazor();

await builder.Build().RunAsync();
