namespace ProstoERP.Framework.StringUtils.Core.Contracts;

public record StringTokenizationContract(string input, Dictionary<string, string>? source = null);
