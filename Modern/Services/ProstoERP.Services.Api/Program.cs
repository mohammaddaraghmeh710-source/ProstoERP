using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Framework.Data.Extensions;
using ProstoERP.Orchestration.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
var moduleAssemblies = builder.AddAllModules();
builder.Services.AddProstoData(builder.Configuration, moduleAssemblies);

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
