using ProstoERP.Framework.Templates.Core.Contracts;

namespace ProstoERP.Framework.Templates.Services.Interfaces;

public interface ITemplateEngine
{
    Task<string> GenerateAsync<TData>(string templateName, TData data, TemplateContext context);
}
