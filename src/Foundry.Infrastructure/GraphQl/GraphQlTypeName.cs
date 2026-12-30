namespace Foundry.Infrastructure.GraphQl;

/// <summary>A type as a GraphQL schema refers to it (<c>[Film!]!</c>): whether it may be null, and the type it names or the one of the elements of its list.</summary>
internal sealed record GraphQlTypeName(string Name, bool Required, GraphQlTypeName? Item)
{
    internal bool IsList => Item is not null;

    internal static GraphQlTypeName Of(string written)
    {
        var required = written.EndsWith('!');
        var type = required ? written[..^1] : written;
        return type.StartsWith('[') ? new(string.Empty, required, Of(type[1..^1])) : new(type, required, null);
    }
}
