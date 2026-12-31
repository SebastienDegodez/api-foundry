namespace Foundry.Domain.Catalogue;

/// <summary>What a GraphQL schema says of an argument or of a field: its default value as the schema writes it, none when it gives none, and its words.</summary>
public sealed record GraphQlMeaning(string? Default, GraphQlWords Words)
{
    public static GraphQlMeaning None { get; } = new(null, GraphQlWords.None);
}
