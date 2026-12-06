namespace Foundry.Domain.Design;

/// <summary>A divergence by its identity: where it is and the rule that found it.</summary>
public sealed record DivergenceKey(DivergencePlace Place, DivergenceRule Rule)
{
    internal static DivergenceKey Of(string part, DivergenceLocation location, FieldPath path, DivergenceRule rule) =>
        new(new DivergencePlace(part, new DivergenceField(location, path)), rule);

    /// <summary>A divergence of a parameter, a header or a status, named in one word.</summary>
    internal static DivergenceKey Named(string part, DivergenceLocation location, string name, DivergenceRule rule) =>
        Of(part, location, name.Length == 0 ? FieldPath.Root() : FieldPath.Of(name), rule);
}
