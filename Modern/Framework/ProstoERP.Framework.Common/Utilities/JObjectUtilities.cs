using Newtonsoft.Json.Linq;

namespace ProstoERP.Framework.Common.Utilities;

public static class JObjectUtilities
{
    public static T? GetData<T>(this JObject json, string path)
    {
        try
        {
            return json.SelectToken(path)!.Value<T>();
        }
        catch
        {
            return default;
        }
    }
}
