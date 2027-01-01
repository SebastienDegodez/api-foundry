namespace Foundry.Domain.Contract;

/// <summary>The names one version of a gRPC service gives its types: those it describes, with their place, and those it only names.</summary>
internal sealed class GrpcVocabulary
{
    private readonly Dictionary<string, FactPlace> described;
    private readonly HashSet<string> names;

    internal GrpcVocabulary(GrpcElements elements)
    {
        described = elements.Types().DistinctBy(type => type.TypeName()).ToDictionary(type => type.TypeName()!, StringComparer.Ordinal);
        names = elements.Names().ToHashSet(StringComparer.Ordinal);
    }

    internal IEnumerable<string> Described => described.Keys;

    internal bool Knows(string name) => names.Contains(name);

    /// <summary>The place of the type of this name; none when this version does not describe it.</summary>
    internal FactPlace? PlaceOf(string name) => described.GetValueOrDefault(name);
}
