namespace ProstoERP.Framework.Templates.Authoring;

internal sealed record Scope(object? Value, Scope? Parent, Dictionary<string, object?> Aliases);
