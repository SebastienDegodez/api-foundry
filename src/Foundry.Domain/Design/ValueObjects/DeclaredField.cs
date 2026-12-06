namespace Foundry.Domain.Design;

/// <summary>
/// What the contract declares of a field a divergence is about (E2.9): whether its object requires it, its type, its
/// format and at most <see cref="MostEnumerated"/> of its enumerated values.
/// </summary>
public sealed record DeclaredField(bool Required, SchemaSpecification Schema)
{
    internal const int MostEnumerated = 10;

    /// <summary>Its type as the contract writes it; empty when it declares none.</summary>
    public string Type() => Schema.Type.Name ?? "";

    /// <summary>Its format as the contract writes it; empty when it declares none.</summary>
    public string Format() => Schema.Format ?? "";

    /// <summary>Its first enumerated values, each as JSON, in contract order.</summary>
    public IReadOnlyList<string> Enumeration() => [.. Schema.Enumeration.First(MostEnumerated).Select(value => value.Json)];
}
