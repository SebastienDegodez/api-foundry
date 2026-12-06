namespace Foundry.Domain.Design;

/// <summary>
/// What one call tells of a divergence besides where it is (E2.9): what the contract declares of its field, and for a
/// value divergence the value it gave, named or withheld.
/// </summary>
internal sealed record FindingDetail(DeclaredField? Declared, NamedValue? Value)
{
    internal static FindingDetail None() => new(null, null);

    internal static FindingDetail DeclaredAs(bool required, SchemaSpecification schema) => new(new DeclaredField(required, schema), null);

    internal static FindingDetail Valued(DeclaredField declared, NamedValue value) => new(declared, value);
}
