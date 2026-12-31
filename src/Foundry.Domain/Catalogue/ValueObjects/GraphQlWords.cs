namespace Foundry.Domain.Catalogue;

/// <summary>What a GraphQL schema says of one of its parts, as written: its description, none when it gives none, and why it is deprecated, none unless it is.</summary>
public sealed record GraphQlWords(string? Description, string? Deprecation)
{
    public static GraphQlWords None { get; } = new(null, null);

    /// <summary>The characters of a description where many lines repeat it.</summary>
    private const int Repeated = 200;

    /// <summary>Its description where many lines repeat it: its start alone when it is long.</summary>
    public string? Summary() => Description is { Length: > Repeated } ? Description[..(char.IsHighSurrogate(Description[Repeated - 1]) ? Repeated - 1 : Repeated)] + "…" : Description;

    /// <summary>Its description; nothing when it gives none.</summary>
    internal IEnumerable<string> Said() => Description is null ? [] : [Description];

    public bool IsDeprecated() => Deprecation is not null;
}
