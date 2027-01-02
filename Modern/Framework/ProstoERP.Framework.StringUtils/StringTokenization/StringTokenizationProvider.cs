using ProstoERP.Framework.StringUtils.Core.Contracts;
using ProstoERP.Framework.StringUtils.Interfaces;

namespace ProstoERP.Framework.StringUtils.StringTokenization;

public class StringTokenizationProvider : IStringTokenization
{
    public string Tokenize(StringTokenizationContract stringTokenizationContract)
    {
        var input = stringTokenizationContract.input;
        var source = stringTokenizationContract.source;
        if (source == null) return input;
        foreach (var item in source)
        {
            if (string.IsNullOrEmpty(item.Key)) continue;
            input = input.Replace(item.Key, item.Value ?? string.Empty);
        }
        return input;
    }
}
