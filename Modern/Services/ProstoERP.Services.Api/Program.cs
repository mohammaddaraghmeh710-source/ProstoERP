using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Orchestration.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.AddAllModules();

var app = builder.Build();
app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.UseAllModules();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ProstoERP API v1"));
}

app.Run();
