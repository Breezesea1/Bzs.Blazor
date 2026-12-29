# Installation after 0.7.0

Install `Bzs.Blazor` in each .NET 10 project that renders the core controls.
For a Blazor Web App that supports Interactive WebAssembly or Interactive Auto,
include the package in both the server host and the WebAssembly client.

In each project directory, install the core preview from NuGet.org.

```sh
dotnet add package Bzs.Blazor --version 0.10.0-preview.1
```

For optional Creative Effects, [build the matching package locally](../../README.md#install-and-register).
Copy the Effects `.nupkg` to a `packages` directory under each project that
uses effects, then run both commands in that project.

```sh
dotnet add package Bzs.Blazor.Effects --version 0.10.0-preview.1 --source ./packages --no-restore
dotnet restore -p:RestoreAdditionalProjectSources=./packages
```

Keep the `Bzs.Blazor` namespace in your Razor imports and call the existing
registration method in each host's `Program.cs`. Shared startup code can call
`AddBzsBlazor()` more than once on the same service collection.

```csharp
using Bzs.Blazor;

builder.Services.AddBzsBlazor();
```

Keep the core stylesheet and the application's generated scoped stylesheet in
the host document. For example, in a Blazor Web App with static asset mapping:

```razor
<link rel="stylesheet" href="@Assets["_content/Bzs.Blazor/bzs.blazor.css"]" />
<link rel="stylesheet" href="@Assets["MyApp.styles.css"]" />
```

Core controls use their default appearance directly in an `EditForm`. Add a
`BzsThemeProvider` when choosing a theme and a `BzsOverlayHost` when using
service-driven dialogs or toasts. Add the separate `Bzs.Blazor.Effects` package
and import `Bzs.Blazor.Effects` when using Creative Effects.

Use the same `EditForm`, `@bind-Value`, and validation setup for the three
interactive render modes. To submit over static SSR, give `EditForm` a
`FormName` and map the posted fields to its model with `SupplyParameterFromForm`.
The [package consumer form](../../scripts/package-consumer/Bzs.Blazor.Consumer.Client/Components/CoreForm.razor)
shows both paths in one component.
