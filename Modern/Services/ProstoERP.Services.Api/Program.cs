using ProstoERP.Framework.Common.Api;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Framework.Common.Mobile;
using ProstoERP.Framework.Data.Extensions;
using ProstoERP.Orchestration.ServiceDefaults;
using ProstoERP.Services.Api.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddScoped<IEmployeeSessionStore, LegacyEmployeeSessionStore>();
builder.Services.AddLocalization();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    context.ProblemDetails.Title = context.ProblemDetails.Status >= 500
        ? SharedResource.ServerError
        : SharedResource.InvalidRequest;
    context.ProblemDetails.Detail = null;
});
builder.Services.AddOpenApi();
var moduleAssemblies = builder.AddAllModules();
builder.Services.AddProstoData(builder.Configuration, moduleAssemblies);

var app = builder.Build();
app.UseRequestLocalization(options =>
{
    options.SetDefaultCulture("ar").AddSupportedCultures("ar", "en").AddSupportedUICultures("ar", "en");
    options.RequestCultureProviders = [new AcceptedLanguageHeaderRequestCultureProvider()];
    options.ApplyCurrentCultureToResponseHeaders = true;
});
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.Append("Vary", "Accept-Language");
        return Task.CompletedTask;
    });
    await next();
});
app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.UseAllModules();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ProstoERP API v1"));
}

app.Run();
