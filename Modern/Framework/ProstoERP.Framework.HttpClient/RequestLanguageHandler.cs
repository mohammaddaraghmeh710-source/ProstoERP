using System.Globalization;
using System.Net.Http.Headers;

namespace ProstoERP.Framework.HttpClient;

public sealed class RequestLanguageHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var locale = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "ar";
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(locale));
        return base.SendAsync(request, cancellationToken);
    }
}
