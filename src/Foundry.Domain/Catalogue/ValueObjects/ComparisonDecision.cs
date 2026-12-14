namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the comparisons kept decide about a version proposed (FR-301, NFR-03): it proposes nothing, a comparison already made
/// stands for it, or it is to compare. The decision reads no change: a caller classifies the contracts only when told to compare.
/// </summary>
public sealed record ComparisonDecision
{
    private ComparisonDecision(bool toCompare, VersionComparison? kept)
    {
        ToCompare = toCompare;
        Kept = kept;
    }

    /// <summary>The version proposes nothing: it has the shape and the version in force.</summary>
    public static ComparisonDecision Nothing { get; } = new(false, null);

    /// <summary>The version is to compare: no comparison made stands for it.</summary>
    public static ComparisonDecision Compare { get; } = new(true, null);

    /// <summary>Whether the version is to compare.</summary>
    public bool ToCompare { get; }

    /// <summary>The comparison already made, with its date, read at the head; none when it proposes nothing or is to compare.</summary>
    public VersionComparison? Kept { get; }

    /// <summary>A comparison already made stands for the version.</summary>
    public static ComparisonDecision Standing(VersionComparison comparison) => new(false, comparison);
}
