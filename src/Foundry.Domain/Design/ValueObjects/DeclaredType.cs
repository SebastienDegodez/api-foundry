namespace Foundry.Domain.Design;

/// <summary>
/// The type a schema declares, as OpenAPI writes it (<c>object</c>, <c>string</c>…; none for an untyped schema), and
/// whether it admits <c>null</c> besides: <c>nullable: true</c> in OpenAPI 3.0, <c>type: [string, "null"]</c> in 3.1
/// (E2.16).
/// </summary>
public sealed record DeclaredType(string Name, bool Nullable)
{
    /// <summary>A type that admits no <c>null</c>.</summary>
    public static DeclaredType Of(string name) => new(name, false);
}
