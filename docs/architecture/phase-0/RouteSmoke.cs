// Standalone legacy Web API 2 regression checks. Never starts IIS or a network listener.
using System;
using System.Net.Http;
using System.Web.Http;
using Newtonsoft.Json.Linq;
using Prosto_ERP_API;

internal static class RouteSmoke
{
    private static void Expect(HttpClient client, string method, string path, int expected, string code = null)
    {
        using (var request = new HttpRequestMessage(new HttpMethod(method), path))
        using (var response = client.SendAsync(request).GetAwaiter().GetResult())
        {
            var status = (int)response.StatusCode;
            Console.WriteLine("{0} {1} {2}", method, path, status);
            if (status != expected) throw new Exception("Expected HTTP " + expected);
            if (code != null)
            {
                var body = JObject.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if ((string)body.SelectToken("Error.Code") != code || (bool?)body["Success"] != false)
                    throw new Exception("Unexpected error contract");
            }
        }
    }

    public static void Main()
    {
        using (var config = new HttpConfiguration())
        {
            WebApiConfig.Register(config);
            using (var client = new HttpClient(new HttpServer(config)))
            {
                client.BaseAddress = new Uri("https://baseline.invalid/");
                foreach (var path in new[] { "api/v1/feedback", "api/v1/feedback/details",
                    "api/v1/customer-feedback", "api/v1/customer-feedback/options", "api/v1/customer/feedback/details" })
                    foreach (var verb in new[] { "GET", "POST", "PUT", "PATCH", "DELETE" })
                        Expect(client, verb, path, 410, "FEEDBACK_MOVED");

                Expect(client, "GET", "api/Get_InfoPages", 401);
                Expect(client, "GET", "api/v1/customer/me", 401);
                Expect(client, "GET", "api/v1/circulars", 404);
                Expect(client, "GET", "api/v1/circulars?employeeNumber=1", 401);
                Expect(client, "GET", "api/v1/correspondence/options", 404);
                Expect(client, "GET", "api/v1/correspondence/options?employeeNumber=1", 401);
                Expect(client, "POST", "api/Logout", 401);
                Expect(client, "POST", "api/v1/customer/logout", 401);
            }
        }
    }
}
