using System.Globalization;
using System.Text.RegularExpressions;
using ProstoERP.Framework.Templates.Core.Resources;

namespace ProstoERP.Framework.Templates.Authoring;

// Walk every expression before rendering, including branches the sample does not execute.
public static class TemplateBindingValidator
{
    private static readonly Regex Expressions = new(@"{{!--[\s\S]*?--}}|{{{?([\s\S]*?)}}}?", RegexOptions.Compiled, TimeSpan.FromSeconds(2));
    private static readonly Regex Tokens = new(@"""(?:\\.|[^""])*""|'(?:\\.|[^'])*'|[()]|(?:\[[^\]]+\]|[^\s()[\]])+", RegexOptions.Compiled, TimeSpan.FromSeconds(2));
    private static readonly HashSet<string> Helpers = ["if", "unless", "each", "with", "ifEquals", "formatDate", "formatNumber", "inc", "split", "csvAt", "lookup"];

    public static void Validate(string source, Dictionary<string, object?> root)
    {
        var scope = new Scope(root, null, new(StringComparer.Ordinal));
        var stack = new Stack<Block>();
        foreach (Match match in Expressions.Matches(source))
        {
            var text = match.Groups[1].Value.Trim().Trim('~').Trim();
            if (text.Length == 0 || text.StartsWith('!')) continue;
            if (text.StartsWith('/')) { if (stack.Count > 0) scope = stack.Pop().Parent; continue; }
            if (text == "else" || text.StartsWith("else ") || text == "^")
            {
                if (stack.Count > 0) scope = stack.Peek().Parent;
                if (text.StartsWith("else ")) Check(text[5..], scope, root, source, match.Index);
                continue;
            }
            var block = text.StartsWith('#') || text.StartsWith('^');
            if (block) text = text[1..].Trim();
            var aliases = Array.Empty<string>();
            var aliasMatch = Regex.Match(text, @"\s+as\s+\|([^|]+)\|$");
            if (aliasMatch.Success)
            {
                aliases = aliasMatch.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                text = text[..aliasMatch.Index];
            }
            var words = Tokens.Matches(text).Select(x => x.Value).ToArray();
            if (words.Length == 0) continue;
            if (block)
            {
                if (!Helpers.Contains(words[0])) Fail(words[0], source, match.Index);
                stack.Push(new(scope));
                var values = ReadArguments(words, 1, scope, root, source, match.Index);
                if (words[0] is "each" or "with")
                {
                    var value = values.FirstOrDefault();
                    if (words[0] == "each") value = ItemShape(value);
                    var names = new Dictionary<string, object?>(StringComparer.Ordinal);
                    if (aliases.Length > 0) names[aliases[0]] = value;
                    if (aliases.Length > 1) names[aliases[1]] = 0m;
                    scope = new(value, scope, names);
                }
            }
            else Check(text.TrimStart('&'), scope, root, source, match.Index);
        }
    }

    private static object? Check(string expression, Scope scope, Dictionary<string, object?> root, string source, int position)
    {
        var words = Tokens.Matches(expression).Select(x => x.Value).ToArray();
        var index = 0;
        if (words.Length > 1 && words[0] != "(")
        {
            if (!Helpers.Contains(words[0])) Fail(words[0], source, position);
            return HelperValue(words[0], ReadArguments(words, 1, scope, root, source, position), source, position);
        }
        return Read(words, ref index, scope, root, source, position);
    }

    private static List<object?> ReadArguments(string[] words, int start, Scope scope, Dictionary<string, object?> root, string source, int position)
    {
        var result = new List<object?>();
        for (var index = start; index < words.Length;)
        {
            if (words[index] == ")") break;
            var equal = words[index].IndexOf('=');
            if (equal > 0) words[index] = words[index][(equal + 1)..];
            result.Add(Read(words, ref index, scope, root, source, position));
        }
        return result;
    }

    private static object? Read(string[] words, ref int index, Scope scope, Dictionary<string, object?> root, string source, int position)
    {
        if (index >= words.Length) return null;
        var word = words[index++];
        if (word == "(")
        {
            if (index >= words.Length) return null;
            var helper = words[index++];
            if (!Helpers.Contains(helper)) Fail(helper, source, position);
            var arguments = new List<object?>();
            while (index < words.Length && words[index] != ")") arguments.Add(Read(words, ref index, scope, root, source, position));
            if (index < words.Length) index++;
            return HelperValue(helper, arguments, source, position);
        }
        if (word.StartsWith('"') || word.StartsWith('\'')) return word[1..^1];
        if (decimal.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) return number;
        if (word is "true" or "false") return word == "true";
        if (word is "null" or "undefined") return null;
        return Resolve(word, scope, root, source, position);
    }

    private static object? Resolve(string path, Scope scope, Dictionary<string, object?> root, string source, int position)
    {
        var original = path;
        while (path.StartsWith("../")) { scope = scope.Parent ?? scope; path = path[3..]; }
        if (path.StartsWith("./")) path = path[2..];
        if (path is "this" or ".") return scope.Value;
        if (path is "@index" or "@first" or "@last" or "@key") return 0m;
        object? value = scope.Value;
        if (path == "@root") return root;
        if (path.StartsWith("@root.")) { value = root; path = path[6..]; }
        if (path.StartsWith("this.")) path = path[5..];
        var parts = Regex.Matches(path, @"\[[^\]]+\]|[^./]+").Select(x => x.Value.Trim('[', ']')).ToArray();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i == 0 && FindAlias(scope, parts[i], out var alias)) { value = alias; continue; }
            if (TryMember(value, parts[i], out var next)) { value = next; continue; }
            Fail(original, source, position);
        }
        return value;
    }

    private static bool FindAlias(Scope? scope, string name, out object? value)
    {
        while (scope != null) { if (scope.Aliases.TryGetValue(name, out value)) return true; scope = scope.Parent; }
        value = null; return false;
    }

    private static bool TryMember(object? value, string name, out object? result)
    {
        if (value is IDictionary<string, object?> dictionary) return dictionary.TryGetValue(name, out result);
        if (value is IList<object?> list)
        {
            if (name == "length") { result = (decimal)list.Count; return true; }
            if (int.TryParse(name, out var index) && index >= 0 && index < list.Count) { result = list[index]; return true; }
            foreach (var item in list) if (TryMember(item, name, out result)) return true;
        }
        result = null; return false;
    }

    private static object? ItemShape(object? value) => value switch
    {
        IList<object?> items => items.Count == 0 ? new Dictionary<string, object?>() : items,
        IDictionary<string, object?> dictionary => dictionary.Values.FirstOrDefault(),
        _ => value
    };

    private static object? HelperValue(string helper, List<object?> args, string source, int position)
    {
        if (helper == "split")
            return (args.FirstOrDefault()?.ToString() ?? "").Split(args.Count > 1 ? args[1]?.ToString() ?? "," : ",", StringSplitOptions.None).Select(x => (object?)x).ToList();
        if (helper == "lookup" && args.Count >= 2)
        {
            var key = args[1]?.ToString() ?? "";
            if (TryMember(args[0], key, out var value)) return value;
            if (args[0] is IDictionary<string, object?>) Fail(key, source, position);
        }
        return "";
    }

    private static void Fail(string field, string source, int position)
    {
        var line = source[..position].Count(x => x == '\n') + 1;
        var column = position - source.LastIndexOf('\n', Math.Max(0, position - 1));
        throw new TemplateAuthoringException(string.Format(TemplatesResource.AuthoringFieldMissing, field, line, column));
    }
}
