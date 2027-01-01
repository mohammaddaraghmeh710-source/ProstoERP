var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../../Services/ProstoERP.Services.Api/ProstoERP.Services.Api.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
