using System.Reflection;
using ProstoERP.Framework.Templates.Services.Interfaces;

namespace ProstoERP.Framework.Templates.Services;

public class EmbeddedTemplateLoader : ITemplateLoader
{
    private readonly Assembly _assembly;
    private readonly string _baseNamespace;

    public EmbeddedTemplateLoader()
    {
        _assembly = Assembly.GetExecutingAssembly();

        // Use reflection to get the root namespace automatically
        _baseNamespace = $"{_assembly.GetName().Name}.Templates";
    }

    public async Task<string> LoadTemplateAsync(string templateName)
    {
        var resourceName = GetResourceName(templateName);

        using var stream = _assembly.GetManifestResourceStream(resourceName);

        if (stream is null)
            throw new FileNotFoundException(
                $"Embedded template '{templateName}' not found. Resource name: '{resourceName}'");

        using var reader = new StreamReader(stream);
        var template = await reader.ReadToEndAsync();

        return template;
    }

    private string GetResourceName(string templateName)
    {
        var normalizedName = templateName.Replace('/', '.').Replace('\\', '.');
        return $"{_baseNamespace}.{normalizedName}";
    }
}
