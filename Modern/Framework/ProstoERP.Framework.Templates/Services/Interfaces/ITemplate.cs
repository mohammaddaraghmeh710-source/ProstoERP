using ProstoERP.Framework.Templates.Core.Contracts;

namespace ProstoERP.Framework.Templates.Services.Interfaces;

public interface ITemplate<TData>
{
    string Generate(TData data, TemplateContext context);
}
