using HandlebarsDotNet;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Templates.Core.Contracts;
using ProstoERP.Framework.Templates.Core.Resources;
using ProstoERP.Framework.Templates.Services.Interfaces;

namespace ProstoERP.Framework.Templates.Services;

public class HandlebarsTemplateProcessor : ITemplateProcessor
{
    private readonly IHandlebars _handlebars;

    public HandlebarsTemplateProcessor()
    {
        _handlebars = Handlebars.Create();
        RegisterHelpers();
    }

    public string ProcessTemplate(string template, object data, TemplateContext context)
    {
        var compiledTemplate = _handlebars.Compile(template);

        // Handle grouping if data is TableTemplateData with GroupBy
        var processedData = data;
        if (data is TableTemplateData tableData && !string.IsNullOrEmpty(tableData.GroupBy))
            processedData = ProcessGroupedData(tableData);

        var templateData = new
        {
            Data = processedData,
            Context = context,
            context.Title,
            context.SubTitle,
            context.GeneratedAt,
            context.IsRtl,
            context.ExtraProperties,
            Year = DateTime.Now.Year.ToString(),
            Resources = new
            {
                OrganizationName = SharedResource.OrganizationName,
                SharedResource.AllRightsReserved,
                SharedResource.For,
                GeneratedOn = SharedResource.CreatedAt,
                GeneratedAt = SharedResource.CreatedAt,
                TemplatesResource.NoRecordsFound
            }
        };

        return compiledTemplate(templateData);
    }

    public async Task<string> ProcessTemplateAsync(string template, object data, TemplateContext context)
    {
        return await Task.FromResult(ProcessTemplate(template, data, context));
    }

    private object ProcessGroupedData(TableTemplateData tableData)
    {
        var groupByIndex = tableData.Headers.FindIndex(h =>
            string.Equals(h, tableData.GroupBy, StringComparison.OrdinalIgnoreCase));

        if (groupByIndex == -1) return tableData;

        var filteredHeaders = tableData.Headers
            .Where((header, index) => index != groupByIndex)
            .ToList();

        var groupedRows = tableData.Rows
            .Where(row => row.Count > groupByIndex)
            .GroupBy(row => row[groupByIndex] ?? string.Empty)
            .Select(group => new
            {
                GroupName = group.Key,
                Rows = group.Select(row => row
                        .Where((cell, index) => index != groupByIndex)
                        .ToList())
                    .ToList()
            })
            .ToList();

        return new
        {
            tableData.Headers,
            FilteredHeaders = filteredHeaders,
            FilteredHeadersColspan = Math.Max(1, filteredHeaders.Count - 1),
            tableData.Rows,
            tableData.Summary,
            tableData.Notes,
            tableData.GroupBy,
            Groups = groupedRows,
            HasGroups = groupedRows.Any()
        };
    }


    private void RegisterHelpers()
    {
        _handlebars.RegisterHelper("formatDate", (writer, context, parameters) =>
        {
            if (parameters.Length > 0 && parameters[0] is DateTime date)
            {
                var format = parameters.Length > 1 ? parameters[1].ToString() : "yyyy-MM-dd";
                writer.WriteSafeString(date.ToString(format));
            }
        });

        _handlebars.RegisterHelper("formatNumber", (writer, context, parameters) =>
        {
            if (parameters.Length > 0 && parameters[0] is decimal number)
            {
                var format = parameters.Length > 1 ? parameters[1].ToString() : "N2";
                writer.WriteSafeString(number.ToString(format));
            }
        });

        _handlebars.RegisterHelper("ifEquals", (writer, options, context, parameters) =>
        {
            if (parameters.Length >= 2 && parameters[0]?.ToString() == parameters[1]?.ToString())
                options.Template(writer, context);
            else
                options.Inverse(writer, context);
        });

        _handlebars.RegisterHelper("inc", (writer, context, parameters) =>
        {
            if (parameters.Length > 0 && int.TryParse(parameters[0].ToString(), out var value))
                writer.WriteSafeString((value + 1).ToString());
        });

        _handlebars.RegisterHelper("embeddedImage", (output, context, arguments) =>
        {
            var filePath = arguments[0]?.ToString();
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                var content = File.ReadAllBytes(filePath);
                var encoded = Convert.ToBase64String(content);

                // Determine MIME type based on file extension
                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                var mimeType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".svg" => "image/svg+xml",
                    _ => "image/png"
                };

                output.Write($"data:{mimeType};base64,{encoded}");
            }
        });
    }
}
