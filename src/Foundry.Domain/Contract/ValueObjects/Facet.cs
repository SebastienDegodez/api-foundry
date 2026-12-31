namespace Foundry.Domain.Contract;

/// <summary>What one fact says at its place (E1.14): its kind and, for a type or an enum value, that value; empty otherwise.</summary>
public sealed record Facet(FacetKind Kind, string Value)
{
    /// <summary>The most characters shown of a default value, which a contract may write as long as itself.</summary>
    private const int MostShown = 200;

    /// <summary>The reason given when the value is absent.</summary>
    public const string ValueAbsent = "facet-value-is-empty-never-absent";

    public FacetKind Kind { get; } = Kind;

    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), ValueAbsent);

    /// <summary>Its kind, then its value, apart (FR-301): the facet in the canonical text of a shape.</summary>
    public string Canonical(char apart) => Kind.Identifier + apart + Value;

    /// <summary>Its value as it is kept and shown: a long default value is cut, though compared whole.</summary>
    public string Shown() => Kind == FacetKind.Default && Value.Length > MostShown ? Value[..WholeCharacters()] + "…" : Value;

    /// <summary>Where the value is cut: never between the two halves of a character.</summary>
    private int WholeCharacters() => char.IsHighSurrogate(Value[MostShown - 1]) ? MostShown - 1 : MostShown;

    /// <summary>Whether it is a type of a GraphQL schema whose values the other one takes: an <c>Int</c> where a <c>Float</c> is expected, in lists alike.</summary>
    internal bool IsCoercedTo(Facet other) =>
        Kind == FacetKind.Type && other.Kind == FacetKind.Type
        && Value.Trim('[', ']') == "Int" && other.Value == Value.Replace("Int", "Float", StringComparison.Ordinal);

    /// <summary>A facet without value: an operation, a property, a required flag.</summary>
    public static Facet Of(FacetKind kind) => new(kind, string.Empty);
}
