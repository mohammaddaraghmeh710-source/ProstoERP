using ProstoERP.Framework.Templates.Core.Contracts;

namespace ProstoERP.Framework.Templates.Services.Interfaces;

public interface ITemplateProcessor
{
    string ProcessTemplate(string template, object data, TemplateContext context);
    Task<string> ProcessTemplateAsync(string template, object data, TemplateContext context);
}
