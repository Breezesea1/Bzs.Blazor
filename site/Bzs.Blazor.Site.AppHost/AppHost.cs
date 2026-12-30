var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Bzs_Blazor_Site>(
    "bzs-site",
    launchProfileName: "http");

builder.Build().Run();
