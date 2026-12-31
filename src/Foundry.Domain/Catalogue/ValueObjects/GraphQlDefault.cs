using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>A default value as a GraphQL schema writes it, its texts written as JSON does (<c>10</c>, <c>"none"</c>, <c>FILM</c>).</summary>
internal sealed record GraphQlDefault(string Value)
{
    /// <summary>The length beyond which a value makes no example.</summary>
    private const int Longest = 200;

    private static readonly string[] JsonWords = ["true", "false", "null"];

    /// <summary>Whether it is one value, short enough to stand in a call: neither a list nor an object.</summary>
    internal bool IsSingle() => Value.Length is > 0 and <= Longest && Value[0] is not ('[' or '{');

    /// <summary>The same value in JSON: the name of a value of an enumeration is a text there.</summary>
    internal JsonNode? InJson() => IsName() ? JsonValue.Create(Value) : JsonNode.Parse(Value);

    private bool IsName() => (char.IsAsciiLetter(Value[0]) || Value[0] == '_') && !JsonWords.Contains(Value);
}
