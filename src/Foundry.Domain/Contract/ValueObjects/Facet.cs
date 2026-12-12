namespace Foundry.Domain.Contract;

/// <summary>What one fact says at its place (E1.14): its kind and, for a type or an enum value, that value; empty otherwise.</summary>
public sealed record Facet(FacetKind Kind, string Value)
{
    /// <summary>The reason given when the value is absent.</summary>
    public const string ValueAbsent = "facet-value-is-empty-never-absent";

    public FacetKind Kind { get; } = Kind;

    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), ValueAbsent);

    /// <summary>Its kind, then its value, apart (FR-301): the facet in the canonical text of a shape.</summary>
    public string Canonical(char apart) => Kind.Identifier + apart + Value;

    /// <summary>A facet without value: an operation, a property, a required flag.</summary>
    public static Facet Of(FacetKind kind) => new(kind, string.Empty);
}
