namespace ProstoERP.Framework.Templates.Services.Interfaces;

public interface ITemplateLoader
{
    Task<string> LoadTemplateAsync(string templateName);
}
