
using ProstoERP.Framework.Templates.Core.Contracts;
using ProstoERP.Framework.Templates.Services.Interfaces;

namespace ProstoERP.Framework.Templates.Services;

public class TemplateEngine : ITemplateEngine
{
    private readonly ITemplateLoader _templateLoader;
    private readonly ITemplateProcessor _templateProcessor;

    public TemplateEngine(ITemplateLoader templateLoader, ITemplateProcessor templateProcessor)
    {
        _templateLoader = templateLoader;
        _templateProcessor = templateProcessor;
    }

    public async Task<string> GenerateAsync<TData>(string templateName, TData data, TemplateContext context)
    {
        var templateContent = await _templateLoader.LoadTemplateAsync(templateName);

        var processedContent = await _templateProcessor.ProcessTemplateAsync(templateContent, data!, context);

        var layoutTemplate = context.UseEmptyLayout ? "Layouts/pdf-empty-layout.hbs" : "Layouts/pdf-layout.hbs";

        var layoutContent = await _templateLoader.LoadTemplateAsync(layoutTemplate);

        var layoutData = new { content = processedContent };

        var finalHtml = await _templateProcessor.ProcessTemplateAsync(layoutContent, layoutData, context);

        return finalHtml;
    }
}
