using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where the request of a verified example goes: its path, its parameters in place, and its query parameters, each a text.</summary>
public sealed record CallAddress(CallPath Path, ValueList<CallMember> Query)
{
    /// <summary>The query string, each parameter escaped, one of several values repeated (<c>status=OPEN&amp;tag=a&amp;tag=b</c>); empty when none is set.</summary>
    internal string QueryText() =>
        string.Join('&', Query.SelectMany(parameter => TextOf(parameter.Value).Select(text => Uri.EscapeDataString(parameter.Name) + "=" + Uri.EscapeDataString(text))));

    /// <summary>The texts of a value sent outside a body: its own, or one per item of a list.</summary>
    internal static IEnumerable<string> TextOf(CallValue value) => value switch
    {
        CallText text => [text.Text],
        CallLiteral literal => [literal.Text],
        CallList list => list.Items.SelectMany(TextOf),
        _ => [],
    };

    /// <summary>Whether this query parameter is set.</summary>
    internal bool HasQuery(string name) => Query.Any(parameter => parameter.Name == name);

    /// <summary>The same address without this query parameter.</summary>
    internal CallAddress WithoutQuery(string name) => this with { Query = [.. Query.Where(parameter => parameter.Name != name)] };
}
