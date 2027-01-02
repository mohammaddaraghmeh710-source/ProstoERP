using ProstoERP.Framework.Templates.Core.Contracts;
namespace ProstoERP.Framework.Templates.Authoring;
public interface ITemplateAuthoringCompiler
{
    string Compile(string source, string? sampleJson, TemplateContext context);
}
