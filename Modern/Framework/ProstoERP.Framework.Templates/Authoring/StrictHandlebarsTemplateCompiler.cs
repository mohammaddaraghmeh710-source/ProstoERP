using System.Globalization;
using System.Text.RegularExpressions;
using HandlebarsDotNet;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Templates.Core.Contracts;
using ProstoERP.Framework.Templates.Core.Resources;

namespace ProstoERP.Framework.Templates.Authoring;

public class StrictHandlebarsTemplateCompiler : ITemplateAuthoringCompiler
{
    public string Compile(string source, string? sampleJson, TemplateContext context)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new TemplateAuthoringException(TemplatesResource.AuthoringSourceRequired);
        var data = TemplateSampleData.Parse(sampleJson);
        var extra = context.ExtraProperties.ToDictionary(x => x.Key, x => (object?)x.Value, StringComparer.Ordinal);
        var root = new Dictionary<string, object?>
        {
            ["Data"] = data, ["ExtraProperties"] = extra, ["Title"] = context.Title,
            ["SubTitle"] = context.SubTitle, ["GeneratedAt"] = context.GeneratedAt, ["IsRtl"] = context.IsRtl,
            ["Year"] = DateTime.UtcNow.Year.ToString(CultureInfo.InvariantCulture),
            ["Context"] = new Dictionary<string, object?> { ["Title"] = context.Title, ["SubTitle"] = context.SubTitle,
                ["GeneratedAt"] = context.GeneratedAt, ["IsRtl"] = context.IsRtl, ["ExtraProperties"] = extra },
            ["Resources"] = new Dictionary<string, object?> { ["OrganizationName"] = SharedResource.OrganizationName,
                ["AllRightsReserved"] = SharedResource.AllRightsReserved, ["For"] = SharedResource.For,
                ["GeneratedOn"] = SharedResource.CreatedAt, ["GeneratedAt"] = SharedResource.CreatedAt,
                ["NoRecordsFound"] = TemplatesResource.NoRecordsFound }
        };
        try
        {
            var handlebars = Handlebars.Create(new HandlebarsConfiguration { ThrowOnUnresolvedBindingExpression = true });
            RegisterHelpers(handlebars);
            var template = handlebars.Compile(source);
            TemplateBindingValidator.Validate(source, root);
            var html = template(root);
            var direction = context.IsRtl ? "rtl" : "ltr";
            if (Regex.IsMatch(html, @"<html\b", RegexOptions.IgnoreCase))
                html = Regex.Replace(html, @"<html\b[^>]*>", match =>
                    Regex.Replace(match.Value, """\sdir\s*=\s*(?:"[^"]*"|'[^']*'|[^\s>]+)""", "", RegexOptions.IgnoreCase).Insert(5, $" dir=\"{direction}\""), RegexOptions.IgnoreCase);
            else html = $"<!DOCTYPE html><html dir=\"{direction}\"><head><meta charset=\"utf-8\"></head><body>{html}</body></html>";
            TemplatePreviewHtml.Validate(html);
            return html;
        }
        catch (TemplateAuthoringException) { throw; }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        {
            throw new TemplateAuthoringException(TemplatesResource.AuthoringCompileFailed);
        }
    }

    private static void RegisterHelpers(IHandlebars handlebars)
    {
        handlebars.RegisterHelper("split", (context, args) =>
            (args.Length > 0 ? args[0]?.ToString() ?? "" : "").Split(args.Length > 1 ? args[1]?.ToString() ?? "," : ",", StringSplitOptions.None));
        handlebars.RegisterHelper("csvAt", (context, args) =>
        {
            var values = args.Length > 0 ? (args[0]?.ToString() ?? "").Split(',', StringSplitOptions.None) : [];
            return args.Length > 1 && int.TryParse(args[1]?.ToString(), out var index) && index >= 0 && index < values.Length ? values[index] : "";
        });
        handlebars.RegisterHelper("formatDate", (writer, context, args) =>
        {
            if (args.Length > 0 && DateTime.TryParse(args[0]?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                writer.Write(date.ToString(args.Length > 1 ? args[1]?.ToString() : "yyyy-MM-dd", CultureInfo.InvariantCulture));
        });
        handlebars.RegisterHelper("formatNumber", (writer, context, args) =>
        {
            if (args.Length > 0 && decimal.TryParse(args[0]?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
                writer.Write(number.ToString(args.Length > 1 ? args[1]?.ToString() : "N2", CultureInfo.InvariantCulture));
        });
        handlebars.RegisterHelper("ifEquals", (writer, options, context, args) =>
        {
            if (args.Length >= 2 && args[0]?.ToString() == args[1]?.ToString()) options.Template(writer, context);
            else options.Inverse(writer, context);
        });
        handlebars.RegisterHelper("inc", (writer, context, args) =>
        {
            if (args.Length > 0 && int.TryParse(args[0]?.ToString(), out var number)) writer.Write(number + 1);
        });
    }
}
