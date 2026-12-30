namespace Foundry.Domain.Catalogue;

/// <summary>How far a comparison went: not at all when the algorithm could not compare the two texts, else everywhere but these places.</summary>
public sealed record ComparisonReach(bool Unavailable, UncomparedPlaces NotCompared)
{
    public static ComparisonReach Whole { get; } = new(false, UncomparedPlaces.None);

    public static ComparisonReach Nowhere { get; } = new(true, UncomparedPlaces.None);
}
