namespace Foundry.Domain.Catalogue;

/// <summary>What a GraphQL schema says of one of its parts, as written: its description, none when it gives none, and why it is deprecated, none unless it is.</summary>
public sealed record GraphQlWords(string? Description, string? Deprecation)
{
    public static GraphQlWords None { get; } = new(null, null);

    public bool IsDeprecated() => Deprecation is not null;
}
