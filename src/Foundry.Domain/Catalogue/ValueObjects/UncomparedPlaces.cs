using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The places a comparison did not compare: nobody can tell from it whether they change. The first ones are named, the others counted.
/// </summary>
public sealed record UncomparedPlaces(ValueList<UncomparedPlace> Named, int Others)
{
    /// <summary>How many are named: a person reads no more of them.</summary>
    private const int Most = 100;

    /// <summary>Everything was compared.</summary>
    public static UncomparedPlaces None { get; } = new([], 0);

    public static UncomparedPlaces Of(IReadOnlyList<UncomparedPlace> places) => new([.. places.Take(Most)], Math.Max(places.Count - Most, 0));

    /// <summary>Whether there is none.</summary>
    public bool AreNone() => Named.Count == 0;
}
