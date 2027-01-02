using System.Net;
using System.Text.RegularExpressions;
using ProstoERP.Framework.Templates.Core.Resources;

namespace ProstoERP.Framework.Templates.Authoring;

public static class TemplatePreviewHtml
{
    public static void Validate(string html)
    {
        var decoded = WebUtility.HtmlDecode(html);
        var options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
        var timeout = TimeSpan.FromSeconds(2);
        if (Regex.IsMatch(decoded, @"<\s*(script|iframe|object|embed|base|link)\b|<\s*meta\b[^>]*http-equiv|@import", options, timeout)) Reject();
        foreach (Match tag in Regex.Matches(decoded, @"<[^>]+>", options, timeout))
        {
            if (Regex.IsMatch(tag.Value, @"\bon[a-z]+\s*=", options, timeout)) Reject();
            foreach (Match attribute in Regex.Matches(tag.Value, """\b(src|href|data|poster|action|background|srcset|xlink:href)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s>]+))""", options, timeout))
                ValidateUrl(attribute.Groups[2].Success ? attribute.Groups[2].Value : attribute.Groups[3].Success ? attribute.Groups[3].Value : attribute.Groups[4].Value);
        }
        foreach (Match url in Regex.Matches(decoded, @"url\s*\((.*?)\)", options, timeout)) ValidateUrl(url.Groups[1].Value.Trim().Trim('"', '\''));
    }

    private static void ValidateUrl(string url)
    {
        url = url.Trim();
        if (url.StartsWith('#')) return;
        if (Regex.IsMatch(url, @"^data:image/(png|jpe?g|gif|webp);base64,[A-Za-z0-9+/=\s]+$", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2))) return;
        Reject();
    }

    private static void Reject() => throw new TemplateAuthoringException(TemplatesResource.AuthoringExternalResource);
}
